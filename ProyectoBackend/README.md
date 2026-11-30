# ProyectoBackend - API REST + MCP + Gemini

Backend en **.NET 10** para la gestión de un catálogo de títulos (películas y series), con arquitectura en capas, persistencia dual (MySQL con EF Core Code First / Memoria), autenticación JWT y servidor/cliente **MCP (Model Context Protocol)** con enrutamiento dual (**Reglas** + **Gemini**).

## Arquitectura de la solución (`ProyectoBackend.slnx`)

- **`ProyectoBackend`** (Web API): Controladores REST (`AuthController`, `TitulosController`, `ConfiguracionController`, `McpController`), orquestación (`Orchestrator`), importación CSV y configuración JWT/Options.
- **`ProyectoBackend.Domain`** (Class Library): Entidades de dominio (`AbstractCatalogo<T>`, `Titulo`, `Pelicula`, `Serie`, `Genero`, `Pais`, `Persona`), DTOs, contrato `ITituloDAO` y `ConfigModel`.
- **`ProyectoBackend.Repositories`** (Class Library): `AppDbContext`, migraciones de EF Core y DAOs (`TituloDaoEf` para MySQL conectado y `TituloDaoDataSet` para memoria desconectado).
- **`ProyectoBackend.McpServer`** (Web / Streamable HTTP): Servidor MCP que expone las *tools* (`contar_titulos`, `buscar_titulos`, `obtener_titulo_por_id`, `filtrar_titulos`) en `/mcp`.
- **`ProyectoBackend.McpClient`** (Class Library): `McpChatService` con enrutador dual (`Reglas` -> fallback a `Llm` con Gemini).

## Puesta en marcha con Docker

1. Crea el archivo `.env` a partir de la plantilla y añade la API Key de **Groq** (se facilitará por separado en la entrega por motivos de seguridad, ya que `.env` no se incluye en el repositorio):
   ```powershell
   Copy-Item .env.example .env
   ```
   > **Nota:** Pega la API Key de Groq facilitada por separado en la variable definida en `.env` (`GEMINI_API_KEY`).
2. Levanta todos los servicios (`mysql`, `api` y `mcpserver`):
   ```powershell
   docker compose up --build
   ```

- **API REST:** `http://localhost:5000`
- **MCP Server:** `http://localhost:5080/mcp`
- **MySQL (desde host):** `127.0.0.1:3307` (`root` / `root`, base de datos `proyecto_ra1`)

## Endpoints principales

- `POST /api/auth/login` — Login (`admin` / `123456`) para obtener el token JWT.
- `GET/POST/PUT/DELETE /api/titulos` — CRUD y paginación de títulos (requiere JWT).
- `GET /api/configuracion` — Estado actual de la configuración.
- `POST /api/configuracion/modo-persistencia` — Cambia entre `Mysql` y `Memoria`.
- `POST /api/mcp/modo-enrutador` — Cambia entre `Reglas` y `Llm`.
- `POST /api/mcp/consultar` — Consultas en lenguaje natural sobre el catálogo vía MCP.
