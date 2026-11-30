# FrontWPF

Cliente de escritorio **WPF (.NET 10)** para la API de [ProyectoBackend](https://github.com/Javimendz/ProyectoBackend) (catálogo de Netflix). Es la interfaz WPF del proyecto final RA1.

## Requisitos

- Windows con el SDK de .NET 10
- Backend (`ProyectoBackend`) en ejecución
- *(Opcional)* Clave de API de [Groq](https://console.groq.com/) para leer las respuestas del chat en voz alta

## Configuración

`appsettings.json` (patrón options, se enlaza a `Config/ConfigModel.cs`):

```json
{
  "ApiUrl": "http://localhost:5000",
  "GroqApiKey": ""
}
```

- `ApiUrl`: `http://localhost:5000` con Docker Compose; `http://localhost:5102` si el backend se lanza con `dotnet run`.
- `GroqApiKey`: también se puede dar con la variable de entorno `GROQ_API_KEY`.

## Ejecución

```bash
dotnet run
```

Usuario de prueba del backend: `admin` / `123456`.

## Pantallas

| Pantalla | Qué hace |
|---|---|
| **Login** | Autentica contra `POST api/auth/login` y guarda el JWT y su caducidad. |
| **Ventana principal (MDI)** | Ventana padre con menú; cada pantalla se abre como documento hijo en una pestaña y se pueden tener varios abiertos a la vez (por ejemplo, varios títulos en edición). |
| **Títulos (Master)** | Listado paginado con búsqueda; editar (botón o doble clic) y eliminar. |
| **Título (Detail)** | Alta de títulos nuevos y edición de los existentes; también permite eliminar. |
| **Configuración** | Muestra y cambia la persistencia (Memoria / MySQL) y el enrutador MCP (Reglas / Llm); importa el CSV de Kaggle a memoria o a MySQL. |
| **Chat MCP** | Consultas en lenguaje natural (`POST api/mcp/consultar`), con lectura opcional en voz alta mediante Groq TTS. |

Todas las llamadas a la API son asíncronas (`async`/`await`), así que la ventana no se bloquea mientras espera.

## Estructura

```
App.xaml(.cs)        Arranque: lee appsettings.json, crea los servicios y muestra el login
Config/              ConfigModel (options) y Rutas de la API
Models/              DTOs compartidos con la API
Services/            ApiClient (HttpClient + JWT), Auth, Títulos, Configuración, Importación, MCP
                     y Sesion (servicios únicos para toda la app)
Views/               LoginWindow, MainWindow (MDI), MasterView, DetailView, ConfiguracionView, McpView
```
