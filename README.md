# Proyecto Final — Catálogo de Títulos (API REST + MCP + Clientes)

Solución completa en **.NET 10** para la gestión y consulta en lenguaje natural de un catálogo de títulos (películas y series de Netflix). El repositorio integra un **backend con API REST y soporte MCP (Model Context Protocol)** junto con **dos clientes independientes**: una aplicación de consola y una aplicación de escritorio WPF.

---

## Arquitectura general

```mermaid
flowchart LR
    C1["ClienteConsola\n(.NET 10 Console)"] -->|HTTP / JWT| API
    C2["FrontWPF\n(.NET 10 WPF MDI)"] -->|HTTP / JWT| API

    subgraph Backend ["ProyectoBackend"]
        API["Web API REST\n(Puerto 5000)"] --> DB[("MySQL / Memoria\n(EF Core / DataSet)")]
        API --> MCP["MCP Server\n(Puerto 5080 /mcp)"]
        API --> LLM["Enrutador Dual\n(Reglas / LLM)"]
    end

    C1 -.->|Opcional TTS| GROQ["Groq API (Voz)"]
    C2 -.->|Opcional TTS| GROQ
```

---

## Estructura del repositorio

| Carpeta | Proyecto | Descripción | Documentación |
|---|---|---|---|
| `ProyectoBackend/` | **Backend API + MCP** | API REST en .NET 10 con arquitectura en capas, autenticación JWT, persistencia dual (MySQL / Memoria), importación de CSV (Kaggle) y servidor/cliente MCP con enrutamiento dual (`Reglas` / `Llm`). | [README Backend](./ProyectoBackend/README.md) |
| `ClienteConsola-master/` | **Cliente de Consola** | Interfaz CLI en .NET 10 para gestionar el catálogo, cambiar configuración, importar datasets y realizar consultas en lenguaje natural vía MCP (con salida en tabla y lectura en voz alta opcional con Groq TTS). | [README Consola](./ClienteConsola-master/README.md) |
| `FrontWPF/` | **Cliente de Escritorio WPF** | Aplicación de escritorio Windows (interfaz MDI con pestañas) en .NET 10 con llamadas asíncronas, CRUD Master/Detail, panel de configuración/importación y chat MCP con Groq TTS opcional. | [README WPF](./FrontWPF/README.md) |
| `piper/` | **Piper TTS (Local)** | Binario de Piper y modelo de voz en español (`es_ES-davefx-medium.onnx`) para lectura en voz alta sin conexión desde los clientes. | — |
| `Capturas/` | **Capturas de pantalla** | Imágenes de demostración de las pantallas de `FrontWPF` y `ClienteConsola-master`. | — |

---

## Requisitos previos

- **Docker Desktop** (recomendado para levantar el backend, MySQL y el servidor MCP).
- **[.NET 10 SDK](https://dotnet.microsoft.com/)** (para ejecutar los clientes y/o el backend en local).
- **Windows** (necesario únicamente para ejecutar `FrontWPF`).
- *(Opcional)* **API Key de [Groq](https://console.groq.com/)** para el enrutador LLM y la síntesis de voz (TTS) en inglés como alternativa a **Piper TTS** (incluido en `piper/` para español en local).

---

## Puesta en marcha rápida

### 1. Levantar el Backend (`ProyectoBackend`)

Desde la carpeta `ProyectoBackend`:

1. Crea el archivo `.env` a partir de la plantilla y configura tu clave de API:
   ```powershell
   cd ProyectoBackend
   Copy-Item .env.example .env
   ```
   > **Nota:** Introduce la clave facilitada en la variable definida en `.env` (`GEMINI_API_KEY`).

2. Inicia los contenedores (`mysql`, `api` y `mcpserver`):
   ```powershell
   docker compose up --build
   ```

Servicios disponibles por defecto:
- **API REST:** `http://localhost:5000`
- **MCP Server:** `http://localhost:5080/mcp`
- **MySQL (host):** `127.0.0.1:3307` (`root` / `root`, BD `proyecto_ra1`)

> **Credenciales de prueba para iniciar sesión en los clientes:** `admin` / `123456`

---

### 2. Ejecutar el Cliente de Consola (`ClienteConsola-master`)

1. *(Opcional)* Configura `appsettings.json` o copia `.env.example` a `.env` con `GROQ_API_KEY` para habilitar la lectura en voz alta (TTS) con Groq; por defecto ya viene configurado **Piper TTS** en español (`piper/voices/es_ES-davefx-medium.onnx`).
2. Ejecuta el proyecto:
   ```powershell
   cd ClienteConsola-master
   dotnet run
   ```

---

### 3. Ejecutar el Cliente de Escritorio (`FrontWPF`)

1. Revisa `appsettings.json` (por defecto apunta a `http://localhost:5000`; usa `http://localhost:5102` si ejecutas el backend directamente con `dotnet run` en lugar de Docker). Por defecto utiliza **Piper TTS** en local (`piper/voices/es_ES-davefx-medium.onnx`); opcionalmente añade `GroqApiKey` o la variable de entorno `GROQ_API_KEY` para TTS con Groq.
2. Ejecuta la aplicación:
   ```powershell
   cd FrontWPF
   dotnet run
   ```

---

## Funcionalidades principales del ecosistema

- **Autenticación segura:** Inicio de sesión y registro de nuevos usuarios en memoria (`POST /api/auth/register`) con generación y validación de tokens **JWT**.
- **Gestión completa del catálogo (CRUD):** Listado paginado, búsqueda, consulta por ID, creación, edición y eliminación de películas y series.
- **Persistencia dual en caliente:** Cambio dinámico entre almacenamiento en **Memoria** (`DataSet`) y **MySQL** (`EF Core Code First`), incluyendo carga de CSV de Kaggle y migración de memoria a base de datos.
- **Consultas en lenguaje natural (MCP):** Integración con Model Context Protocol (`contar_titulos`, `buscar_titulos`, `obtener_titulo_por_id`, `filtrar_titulos`) con selector de enrutador (`Reglas` / `Llm`) y reproducción opcional de respuestas por voz mediante **Piper TTS** (local en español) o **Groq TTS**.

---

## Endpoints principales de la API

| Método | Ruta | Descripción |
|---|---|---|
| `POST` | `/api/auth/login` | Autenticación y obtención de token JWT. |
| `POST` | `/api/auth/register` | Registro de un nuevo usuario y obtención de token JWT. |
| `GET / POST / PUT / DELETE` | `/api/titulos` | CRUD y paginación de títulos (requiere JWT). |
| `POST` | `/api/titulos/importar` | Importación del CSV de Kaggle o migración de memoria a MySQL (requiere JWT). |
| `GET` | `/api/configuracion` | Consulta del estado actual de configuración. |
| `POST` | `/api/configuracion/modo-persistencia` | Cambia entre `Mysql` y `Memoria`. |
| `POST` | `/api/mcp/modo-enrutador` | Cambia entre `Reglas` y `Llm`. |
| `POST` | `/api/mcp/consultar` | Consultas en lenguaje natural sobre el catálogo vía MCP. |

---

## Capturas de pantalla

### Cliente de Escritorio (`FrontWPF`)

| Login | Registro | Pantalla principal |
|---|---|---|
| ![Login WPF](./Capturas/LoginWPF.png) | ![Registro WPF](./Capturas/RegistroWPF.png) | ![Pantalla principal WPF](./Capturas/PantallaPrincipal.png) |

| Nuevo título | Configuración e importación | Chatbot MCP |
|---|---|---|
| ![Nuevo título WPF](./Capturas/NuevoTItutlo.png) | ![Configuración WPF](./Capturas/Configuracion.png) | ![Chatbot MCP WPF](./Capturas/Chatbot.png) |

### Cliente de Consola (`ClienteConsola-master`)

| Login | Menú principal | Listar títulos |
|---|---|---|
| ![Login Consola](./Capturas/LoginConsola.png) | ![Menú Consola](./Capturas/menuConsola.png) | ![Listar Consola](./Capturas/listarConsola.png) |

| Ver título | Crear título | Actualizar título |
|---|---|---|
| ![Ver Consola](./Capturas/verConsola.png) | ![Crear Consola](./Capturas/crearConsola.png) | ![Actualizar Consola](./Capturas/actualizarConsola.png) |

| Configuración | Importación |
|---|---|
| ![Configuración Consola](./Capturas/ConfiguracionConsola.png) | ![Importar Consola](./Capturas/ImportarConsola.png) |
