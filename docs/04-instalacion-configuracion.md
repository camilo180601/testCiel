# Instalación y Configuración — Trivia Game

**Prueba técnica · Ingeniero de desarrollo de software**
Camilo · Junio de 2026

---

Todo lo que sigue lo ejecuté de principio a fin en una Mac con Apple Silicon, que es quizás el escenario más quisquilloso para SQL Server (la imagen oficial es x86 y corre emulada). Si los pasos funcionan ahí, en Linux o Windows con Docker funcionan igual o mejor; las diferencias las anoto donde aparecen.

**Lo que se necesita:** .NET SDK 8.0, Docker funcionando, y unos 10 minutos la primera vez (casi todos descargando la imagen de SQL Server).

## 1. .NET SDK 8

Si `dotnet --version` ya responde `8.x`, salte al paso 2.

En macOS preferí el script oficial de instalación en lugar de Homebrew, porque no pide sudo y deja todo en el home del usuario:

```bash
curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
chmod +x /tmp/dotnet-install.sh
/tmp/dotnet-install.sh --channel 8.0 --install-dir $HOME/.dotnet

# y que el shell lo encuentre (zsh):
echo 'export PATH="$HOME/.dotnet:$PATH"' >> ~/.zshrc
source ~/.zshrc
```

La alternativa con Homebrew es `brew install --cask dotnet-sdk`. Cualquiera de las dos sirve; verifique con `dotnet --version`.

## 2. SQL Server en Docker

```bash
docker run -d --name sqlserver-trivia \
  -e "ACCEPT_EULA=Y" \
  -e "MSSQL_SA_PASSWORD=TriviaGame2026!" \
  -p 1433:1433 \
  mcr.microsoft.com/mssql/server:2022-latest
```

**Nota para Apple Silicon:** Docker va a soltar un warning de que la imagen es `linux/amd64` y la máquina es `arm64`. Es esperado — la imagen corre emulada con Rosetta y funciona sin problemas (así está corriendo en la máquina donde se desarrolló esto). Si el contenedor llegara a morir al arrancar, active "Use Rosetta for x86_64/amd64 emulation" en los ajustes de Docker Desktop; como plan B existe la imagen ARM nativa `mcr.microsoft.com/azure-sql-edge`.

SQL Server tarda entre 10 y 30 segundos en estar listo de verdad (el contenedor "corriendo" no significa que ya acepte conexiones). Para confirmar:

```bash
docker logs sqlserver-trivia 2>&1 | grep "ready for client connections"
```

Cuando esa línea aparezca, siga.

## 3. Crear la base de datos con el script

Desde la raíz del proyecto:

```bash
docker cp db/script.sql sqlserver-trivia:/tmp/script.sql
docker exec sqlserver-trivia /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P 'TriviaGame2026!' -C -i /tmp/script.sql
```

Dos detalles de ese comando que pueden ahorrar una búsqueda en Google: la ruta de `sqlcmd` en la imagen 2022 es `mssql-tools18` (no `mssql-tools`, que era la de versiones anteriores), y la bandera `-C` es necesaria porque la herramienta nueva valida el certificado TLS y el del contenedor es autofirmado.

Si todo salió bien, el script termina imprimiendo su propia verificación:

```
Tabla           Registros
--------------- -----------
Categorias                5
Preguntas                30
Opciones                120
Configuraciones           1
PremiosRonda              5
```

El script se puede ejecutar las veces que quiera: crea lo que falta y no duplica lo que ya existe.

¿Y si se salta este paso completo? La aplicación también sabe arrancar contra un servidor sin la base: la crea y la siembra sola al iniciar. Dejé los dos caminos a propósito — el script porque es el entregable formal, y el automático porque hace imposible quedar en un estado a medias.

## 4. La cadena de conexión

Vive en `src/TriviaGame.Web/appsettings.json`:

```json
"ConnectionStrings": {
  "TriviaDb": "Server=localhost,1433;Database=TriviaGame;User Id=sa;Password=TriviaGame2026!;TrustServerCertificate=True;Encrypt=False"
}
```

Si creó el contenedor con otra contraseña u otro puerto, este es el único lugar que hay que tocar.

Sé que una contraseña en texto plano dentro del repositorio es mala práctica, y quiero dejar constancia de que es deliberado: en un proyecto real iría en *user-secrets* durante desarrollo y en variables de entorno o un gestor de secretos en despliegue. Aquí está a la vista únicamente para que la evaluación no requiera pasos extra.

## 5. Compilar, probar, ejecutar

```bash
dotnet build    # restaura y compila los 5 proyectos
dotnet test     # 16 pruebas — corren en memoria, no necesitan SQL Server
dotnet run --project src/TriviaGame.Web
```

La aplicación queda fija en el puerto 5080 (lo dejé clavado en `launchSettings.json` para que esta guía no mienta):

- **El juego:** http://localhost:5080
- **La API documentada (Swagger):** http://localhost:5080/swagger

En la primera pantalla se puede jugar directamente: nombre, iniciar, y las preguntas van subiendo de nivel. El bloque "⚙️ Configurar el juego" edita los premios por ronda y el historial muestra las partidas anteriores con su resultado.

## 6. Probar la API a mano (opcional)

Todo se puede hacer desde Swagger, pero por si prefiere la terminal:

```bash
# Iniciar partida — la respuesta trae el id de la partida y la primera pregunta
curl -s -X POST http://localhost:5080/api/games \
  -H "Content-Type: application/json" \
  -d '{"playerName":"Camilo"}'

# Responder (ids tomados de la respuesta anterior)
curl -s -X POST http://localhost:5080/api/games/{GAME_ID}/answer \
  -H "Content-Type: application/json" \
  -d '{"optionId": 123}'

# Retirarse conservando el acumulado
curl -s -X POST http://localhost:5080/api/games/{GAME_ID}/retire

# Fin del juego forzado
curl -s -X POST http://localhost:5080/api/games/{GAME_ID}/force-end

# Cambiar los premios
curl -s -X PUT http://localhost:5080/api/configuration \
  -H "Content-Type: application/json" \
  -d '{"name":"Premios dobles","roundPrizes":[
        {"roundNumber":1,"prize":200000},{"roundNumber":2,"prize":500000},
        {"roundNumber":3,"prize":1000000},{"roundNumber":4,"prize":2000000},
        {"roundNumber":5,"prize":10000000}]}'
```

## Cuando algo no funciona

| Síntoma | Qué suele ser | Qué hacer |
|---|---|---|
| `Connection refused` en el 1433 | SQL Server todavía arrancando, o el contenedor se detuvo | `docker logs sqlserver-trivia`; si está detenido, `docker start sqlserver-trivia` |
| `Login failed for user 'sa'` | La contraseña del contenedor no coincide con `appsettings.json` | Alinear las dos; si cambió la del contenedor, hay que recrearlo |
| Error de certificado al conectar | Falta `TrustServerCertificate=True` | Ya viene en la cadena por defecto; revisar si la modificó |
| El puerto 5080 está ocupado | Otro proceso lo tiene | Cambiar `applicationUrl` en `src/TriviaGame.Web/Properties/launchSettings.json` |
| El contenedor muere al arrancar (Apple Silicon) | Emulación x86 sin Rosetta | Activar Rosetta en Docker Desktop, o usar `azure-sql-edge` |
| El 1433 está ocupado | Otra instancia de SQL Server local | Mapear otro puerto (`-p 14333:1433`) y ajustar la cadena de conexión |

## Borrar todo

```bash
docker rm -f sqlserver-trivia
```

Eso elimina el contenedor y la base de datos con él. El repositorio no guarda ningún estado.
