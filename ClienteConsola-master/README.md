# ClienteConsola

Cliente de consola en **.NET 10** para interactuar con la API de `ProyectoBackend`.

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- Backend (`ProyectoBackend`) en ejecución
- *(Opcional)* Clave de API de [Groq](https://console.groq.com/) para reproducción de voz (TTS)

## Configuración

1. **URL de la API y voz** en `appsettings.json`:
   ```json
   {
     "ApiUrl": "http://localhost:5000",
     "GroqApiKey": "",
     "PiperVoice": "piper/voices/es_ES-davefx-medium.onnx"
   }
   ```

2. **Variables de entorno (`.env`)** para TTS con Groq:
   Copia `.env.example` a `.env` y añade tu clave:
   ```env
   GROQ_API_KEY=tu_api_key_de_groq
   ```

## Ejecución

```bash
dotnet run
```

Usuario de prueba del backend: `admin` / `123456`.

## Funcionalidades

- **Autenticación**: inicio de sesión con JWT.
- **Configuración**: consulta y cambio del modo de persistencia (`memoria` / `mysql`).
- **Importación**: carga del dataset de Kaggle y migración de memoria a MySQL.
- **Títulos**: listado paginado, consulta por ID, creación, edición y eliminación.
- **MCP (Lenguaje natural)**:
  - Consultas en lenguaje natural (`POST api/mcp/consultar`) con formato de tabla para listas JSON.
  - Cambio de modo del enrutador entre `Reglas` y `Llm` (`POST api/mcp/modo-enrutador`).
  - Lectura en voz alta de las respuestas mediante **Piper TTS** en español (`piper/voices/es_ES-davefx-medium.onnx`) o Groq TTS (`canopylabs/orpheus-v1-english`).
