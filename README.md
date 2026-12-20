# Portafolio FullStack · Inventarios

![Backend CI/CD](https://github.com/Androssi-01/Inventarios/actions/workflows/azure-backend.yml/badge.svg)

Aplicación web de gestión de **clientes, productos, proveedores y su relación muchos a muchos**, construida como proyecto de portafolio. Incluye autenticación JWT con roles, API documentada con OpenAPI, pruebas automatizadas, migraciones con EF Core y despliegue continuo en Azure.

## Demo en vivo

| Recurso | Enlace |
|---|---|
| Aplicación (frontend) | https://green-plant-01fb5c310.3.azurestaticapps.net |
| API (backend) | https://portafolio-api-auenb2a4e3evcth0.westus2-01.azurewebsites.net |
| Documentación de la API | Sección **API Docs** dentro de la aplicación, o `/openapi/v1.json` en la API |
| Estado de la API | `/health/live` (sin base de datos) y `/health` (con base de datos) |

**Cuenta de demostración (solo lectura):** `demo@portafolio.com` / `Demo123!`
También está disponible el botón **Usar cuenta de demostración** en la pantalla de inicio de sesión.

> **Nota sobre los niveles gratuitos.** La API corre en Azure App Service F1 y la base de datos en Azure SQL de nivel gratuito, que se pausa por inactividad. La **primera petición del día puede tardar varios segundos** (arranque en frío y reanudación de la base). Si el inicio de sesión o una lista falla en ese momento, la aplicación muestra un mensaje claro y un botón **Reintentar**.

## Arquitectura

```mermaid
flowchart LR
    U[Navegador] --> F["React 19 + Vite<br/>Azure Static Web Apps"]
    F -- "HTTPS + JWT" --> A[".NET 10 Minimal API<br/>Azure App Service Linux F1"]
    A -- "EF Core" --> D[("Azure SQL<br/>nivel gratuito")]
    G[GitHub Actions] -. "despliegue" .-> F
    G -. "test → build → deploy → smoke test" .-> A
```

## Stack

| Capa | Tecnologías |
|---|---|
| Backend | .NET 10, Minimal APIs, EF Core 10 (SQL Server), FluentValidation, JWT Bearer, OpenAPI |
| Frontend | React 19, Vite, React Router, Axios, Bootstrap, swagger-ui-react |
| Base de datos | Azure SQL (producción) · SQL Server 2022 en contenedor (local) |
| Pruebas | xUnit, `WebApplicationFactory` (pruebas de integración) |
| DevOps | Docker Compose, GitHub Actions, Azure App Service, Azure Static Web Apps |

## Funcionalidades

- **CRUD** de clientes, productos y proveedores, y de la relación producto–proveedor (llave compuesta con precio de compra).
- **Roles:** `Demo` (solo lectura) y `Admin` (lectura y escritura). La interfaz oculta las acciones de escritura a la cuenta Demo y la API las rechaza con `403`.
- **Paginación, búsqueda y ordenamiento** en la API (`Pagina`, `Tamano` hasta 50, `Buscar`, `OrdenarPor`, `Dir`; `PrecioMin` y `PrecioMax` en productos), con desempate estable por `Id`.
- **Validación** de entradas con FluentValidation y respuestas `ValidationProblem` que el frontend muestra campo por campo.
- **Manejo de errores centralizado:** `409` para duplicados o datos relacionados, `503` cuando la base de datos no está disponible.
- **Sesión:** el cliente HTTP intercepta los `401`, limpia la sesión y redirige al inicio.

### Endpoints principales

| Ruta | Lectura | Escritura |
|---|---|---|
| `POST /api/auth/login` | público (con límite de intentos) | — |
| `/api/clientes` | autenticado | Admin |
| `/api/productos` | autenticado | Admin |
| `/api/proveedores` | autenticado | Admin |
| `/api/productos-proveedores` | autenticado | Admin |
| `GET /health/live`, `GET /health` | público | — |

## Seguridad

- **JWT** con emisor, audiencia y firma validados, expiración configurable (`Jwt:ExpiresMinutes`, 60 minutos por defecto) y tolerancia de reloj de 30 segundos.
- La API **no arranca** si `Jwt:Key` falta o tiene menos de 32 caracteres (decisión intencional).
- **Limitación de intentos de inicio de sesión:** 5 por minuto por IP, configurable. Al excederlo responde `429` con `Retry-After`.
- **Sin secretos en el repositorio:** `appsettings.json` no contiene la clave JWT; en local se usan *user secrets* o `.env` (ignorado por Git), y en Azure, variables de entorno.
- **CORS** restringido al dominio del frontend mediante `Cors__AllowedOrigins`.
- Registro de eventos de autenticación con `ILogger` (categoría `Portafolio.Auth`).

## Estructura del repositorio

```
.
├── Portafolio.Backend/Portafolio.API/   # API .NET (endpoints, modelos, validadores, migraciones)
├── Portafolio.API.Tests/                # Pruebas unitarias y de integración
├── Portafolio.Frontend.React/           # Aplicación React + Vite
├── Scripts/                             # Scripts SQL numerados e histórico del esquema
├── init.sql                             # Esquema y datos de demostración para Docker
├── docker-compose.yml
├── .env.example
└── .github/workflows/                   # azure-backend.yml y workflow del frontend
```

La carpeta `Portafolio.Frontend.Blazor` corresponde a un frontend alternativo previsto como trabajo futuro y no forma parte del despliegue actual.

## Ejecución local

### Opción 1: Docker Compose (recomendada)

1. Copia `.env.example` a `.env` y completa los valores:

   ```env
   SQL_SA_PASSWORD=<contraseña segura de SQL Server>
   JWT_KEY=<clave de al menos 32 caracteres>
   Admin_Email=<correo de la cuenta Admin>
   Admin_Password=<contraseña de la cuenta Admin>
   ```

   SQL Server exige contraseñas complejas (mínimo 8 caracteres, con mayúsculas, minúsculas y números o símbolos). Si omites `Admin_Email` y `Admin_Password`, la cuenta Admin queda deshabilitada y solo funciona la cuenta Demo.

2. Levanta los servicios:

   ```bash
   docker compose up -d --build
   ```

3. Abre:
   - Frontend: http://localhost:5173
   - API: http://localhost:5205 (documentación en `/openapi/v1.json`)

El servicio `db-init` ejecuta `init.sql` **solo si la base `PortafolioDB` no existe**: crea el esquema, el historial de migraciones y datos de demostración. Para recrear la base desde cero: `docker compose down -v` y volver a levantar.

El frontend se compila en una imagen de Node 22 y se sirve con **Nginx**, que cumple dos funciones: devolver `index.html` para las rutas de React Router (así recargar `/productos` no da 404) y **reenviar `/api` y `/openapi` al servicio `backend`**. El navegador solo habla con un origen (`localhost:5173`), por lo que en Docker no interviene CORS y el cliente HTTP usa su base por defecto (`/api`). Un `.dockerignore` excluye `node_modules`, `dist` y los archivos `.env` del contexto de compilación.

### Opción 2: sin Docker

Requisitos: .NET 10 SDK, Node.js y una instancia de SQL Server.

```bash
# API
cd Portafolio.Backend/Portafolio.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<cadena de conexión>"
dotnet user-secrets set "Jwt:Key" "<clave de al menos 32 caracteres>"
dotnet user-secrets set "Admin:Email" "<correo admin>"
dotnet user-secrets set "Admin:Password" "<contraseña admin>"
dotnet run --launch-profile http      # http://localhost:5205

# Frontend (en otra terminal)
cd Portafolio.Frontend.React
npm install
npm run dev                           # http://localhost:5173
```

En desarrollo, Vite redirige `/api` y `/openapi` a `http://localhost:5205`. No hace falta configurar nada más: sin `VITE_API_URL`, el cliente HTTP usa `/api` como base y pasa por ese proxy.

## Pruebas

```bash
dotnet test Portafolio.API.Tests/Portafolio.API.Tests.csproj
```

La suite tiene **68 pruebas** que no requieren base de datos:

- **Validadores** de Cliente, Producto, Proveedor y ProductoProveedor.
- **`JwtTokenService`:** configuración, expiración y claims.
- **Integración** con `WebApplicationFactory`: inicio de sesión de Demo y Admin, `401` sin token o con token manipulado, `403` en escrituras con rol Demo, `/health/live` y límite de intentos (`429` con `Retry-After`).

## Base de datos y migraciones

El esquema vive en **EF Core** (`Portafolio.Backend/Portafolio.API/Migrations`). La base de Azure se creó originalmente a mano, por lo que se adoptó una **línea base**: `InitialCreate` se registró como aplicada en `__EFMigrationsHistory` sin ejecutarse.

| Ubicación | Contenido |
|---|---|
| `Scripts/historico/` | Scripts con los que se creó el esquema a mano al inicio del proyecto |
| `Scripts/002_ampliar_columnas.sql` | Ampliación de precios a `DECIMAL(18,2)` y longitudes a 255 en Productos |
| `Scripts/003_baseline_efcore.sql` | Línea base: historial de migraciones e índice de la llave foránea |
| `Scripts/004_alinear_clientes.sql` | Alinea `Clientes.Nombre` y `Clientes.Email` a 255 caracteres |
| `init.sql` | Esquema completo + línea base + datos de demostración (solo Docker local) |

**Flujo para un cambio de esquema:**

```bash
# 1. Modificar el modelo y/o DbContext, luego generar la migración
dotnet ef migrations add NombreDelCambio --project Portafolio.Backend/Portafolio.API

# 2. Generar un script idempotente (omite lo ya aplicado) y revisarlo
dotnet ef migrations script --idempotent \
  --project Portafolio.Backend/Portafolio.API \
  --output Scripts/005_nombre_del_cambio.sql

# 3. Aplicar el script en Azure SQL (por ejemplo desde el editor de consultas del portal)
```

En la base local de Docker, que ya incluye la línea base, `dotnet ef database update` aplica solo las migraciones nuevas.

La API **no aplica migraciones al arrancar**. Con el nivel gratuito (arranque lento y base pausada) y permisos mínimos, se prefirió un paso explícito y revisable.

## DevOps

**Docker Compose** orquesta cuatro servicios: `sqlserver`, `db-init` (inicialización única), `backend` y `frontend`.

**GitHub Actions**

- `azure-backend.yml` se dispara con cambios en `Portafolio.Backend/**`, `Portafolio.API.Tests/**` o el propio workflow, y también manualmente. Ejecuta `test → build → deploy → smoke test`: si los tests fallan no se despliega, y tras el despliegue se consulta `/health/live` con reintentos (hasta 3 minutos) para confirmar que la API responde. El chequeo de `/health` (con base de datos) es informativo y no bloquea, porque una base pausada no indica un despliegue fallido.
- El workflow del frontend compila con Vite y publica en Azure Static Web Apps solo cuando cambian los archivos del frontend.

**Variables de entorno de la API en Azure**

| Variable | Descripción |
|---|---|
| `ConnectionStrings__DefaultConnection` | Cadena de conexión a Azure SQL |
| `Jwt__Key` | Clave de firma (mínimo 32 caracteres) |
| `Jwt__Issuer`, `Jwt__Audience` | Emisor y audiencia del token |
| `Admin__Email`, `Admin__Password` | Credenciales de la cuenta Admin |
| `Cors__AllowedOrigins` | Orígenes permitidos, separados por comas |
| `RateLimit__Login__Permit`, `RateLimit__Login__WindowSeconds` | Opcionales: intentos permitidos (5) y ventana en segundos (60) |

La URL de la API para el frontend (`VITE_API_URL`) se define en el workflow de Static Web Apps, ya que Vite la incrusta en tiempo de compilación.

## Decisiones técnicas

- **Minimal APIs con filtros de endpoint** para validación, en lugar de controladores: menos código repetitivo y validación explícita por ruta.
- **DTOs como `record`** para separar el contrato HTTP del modelo de datos.
- **Paquetes de la serie 10.x:** EF Core 11 es incompatible con `net10.0`, por lo que las versiones se fijan a `10.0.*`.
- **Resiliencia:** `EnableRetryOnFailure` en EF Core para tolerar la reanudación de la base gratuita.
- **Dos sondas de salud:** `/health/live` para saber si el proceso responde y `/health` para incluir la base de datos.
- **Llaves foráneas sin cascada** (`NO ACTION`): borrar un registro con relaciones devuelve un `409` explicativo en vez de eliminar datos en silencio.

## Limitaciones conocidas y mejoras previstas

- Las cuentas Demo y Admin se validan contra configuración; **no hay tabla de usuarios con contraseñas con hash**. Es la mejora de seguridad más importante pendiente.
- Pruebas de integración de los flujos de escritura con Admin (requieren SQL Server real en CI).
- Tablero con contadores, sección «Acerca del proyecto», notificaciones tipo *toast* y búsqueda y filtros visibles en la interfaz (la API ya los soporta).
- Application Insights para observabilidad.
- Frontend alternativo en Blazor.
