
# Innovation Hub

Proyecto de SOFT-12, Programación Web Avanzada. Innovation Hub es una aplicación para publicar iniciativas, encontrar personas con competencias complementarias, gestionar solicitudes de participación y organizar equipos y proyectos.

## Integrantes

- Alexander González Castillo
- Carlos I. Morales Rojas

**Sección:** SCV2  
**Periodo:** III cuatrimestre 2026  
**Docente:** Álvaro Cordero Peña

## Tecnologías

- HTML, Sass, Bootstrap y JavaScript.
- React y Vite.
- Node.js, Express y MongoDB.
- C# y ASP.NET Core (.NET 10).
- Entity Framework Core.
- Microsoft SQL Server.
- Git y GitHub.

## Estructura del repositorio

| Directorio | Descripción |
|---|---|
| `avance1/` | Prototipo inicial de la aplicación. |
| `cliente/` | Interfaz desarrollada en React. |
| `servidor/` | API REST en Express y MongoDB. |
| `servidor-net/` | API REST en ASP.NET Core y SQL Server. |
| `docs/` | Documentación técnica, contrato de API y diseño de datos. |
| `pruebas/` | Solicitudes HTTP y pruebas de la API. |

## Entrega final

La entrega final consiste en implementar una API REST con ASP.NET Core, Entity Framework Core y SQL Server, reutilizando el cliente React desarrollado en los avances anteriores.

Se conserva el contrato de la API para los recursos implementados, permitiendo utilizar el mismo cliente mediante el cambio de la variable de entorno `VITE_API_URL`.

### Alcance

Los recursos seleccionados para esta entrega son:

- **Autenticación:** registro, inicio de sesión, consulta del usuario autenticado y cierre de sesión.
- **CRUD A — Iniciativas:** creación, consulta, actualización y eliminación de iniciativas.
- **CRUD B — Solicitudes de participación:** creación, consulta, actualización, cancelación, aceptación y rechazo de solicitudes.
- **Recurso auxiliar:** consulta del catálogo de competencias.

Se implementan las reglas de autorización, propiedad, visibilidad, capacidad de los equipos y transiciones de estado correspondientes a estos recursos.

Los CRUD de usuarios, equipos y proyectos quedan fuera del alcance seleccionado para la entrega final en .NET.

### Arquitectura

La API utiliza una arquitectura organizada en capas:

```text
Cliente React
      |
      | HTTP / JSON
      v
Controladores ASP.NET Core
      |
      v
Servicios
      |
      v
Entity Framework Core / DbContext
      |
      v
SQL Server
```

La estructura del servidor .NET es la siguiente:

| Directorio | Responsabilidad |
|---|---|
| `Controllers/` | Recepción de solicitudes HTTP y generación de respuestas. |
| `Servicios/` | Validaciones, autorización y reglas de negocio. |
| `Dtos/` | Contratos de entrada y salida de datos mediante records. |
| `Modelos/` | Entidades correspondientes a las tablas de SQL Server. |
| `Datos/` | DbContext y configuración del modelo relacional. |
| `sql/` | Scripts de creación y carga inicial de la base de datos. |

## Requisitos de instalación

- Node.js y npm.
- SDK de .NET 10.
- Microsoft SQL Server.
- Una herramienta para ejecutar consultas SQL, como SQL Server Management Studio o la extensión MSSQL de Visual Studio Code.
- Git.

## Configuración de la entrega final

### 1. Clonar el repositorio

```bash
git clone https://github.com/agonzalezcast/innovation-hub.git
cd innovation-hub
```

### 2. Configurar SQL Server

Conectarse a una instancia de SQL Server y ejecutar los siguientes scripts en orden:

1. [`01-esquema.sql`](servidor-net/sql/01-esquema.sql): crea la base de datos `innovation_hub`, sus tablas, relaciones y restricciones.
2. [`02-competencias.sql`](servidor-net/sql/02-competencias.sql): carga el catálogo de competencias.
3. [`03-datos-prueba.sql`](servidor-net/sql/03-datos-prueba.sql): carga usuarios, iniciativas, integrantes y solicitudes de ejemplo.

El primer script está destinado a una instalación nueva de la base de datos.

Los scripts de carga inicial pueden ejecutarse nuevamente sobre los datos iniciales sin duplicar los registros.

Se verificó la reconstrucción de la base de datos desde cero y su funcionamiento con la API y el cliente React.

### 3. Configurar el servidor .NET

Desde la raíz del repositorio:

```bash
cd servidor-net
dotnet restore
```

Configurar la cadena de conexión mediante User Secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:InnovationHub" "Server=localhost\SQLEXPRESS;Database=innovation_hub;Trusted_Connection=True;TrustServerCertificate=True;"
```

El nombre del servidor debe ajustarse a la instancia de SQL Server disponible en el equipo.

La cadena de conexión no se almacena en el repositorio.

### 4. Ejecutar el servidor .NET

Desde el directorio `servidor-net`:

```bash
dotnet run
```

La API estará disponible en:

```text
http://localhost:5005/api
```

### 5. Configurar el cliente React

En una segunda terminal, desde la raíz del repositorio:

```bash
cd cliente
npm install
```

Crear o modificar el archivo `cliente/.env`:

```env
VITE_API_URL=http://localhost:5005/api
```

### 6. Ejecutar el cliente React

Desde el directorio `cliente`:

```bash
npm run dev
```

Abrir la dirección indicada por Vite, normalmente:

```text
http://localhost:5173
```

## Datos de prueba

El script de datos iniciales incluye cuatro usuarios de demostración, seis iniciativas con diferentes niveles de visibilidad y cuatro solicitudes con distintos estados.

### Usuarios de demostración

| Nombre | Correo | Tipo |
|---|---|---|
| Laura Méndez Rojas | laura@example.com | Estudiante |
| Diego Vargas Mora | diego@example.com | Estudiante |
| Sofía Castro Solano | sofia@example.com | Docente |
| Andrés Ramírez Vega | andres@example.com | Administrativo |

La contraseña de todas las cuentas de demostración es:

```text
Prueba123!
```

Estas credenciales son exclusivamente para pruebas locales.

### Datos iniciales

| Recurso | Cantidad |
|---|---:|
| Usuarios | 4 |
| Competencias | 5 |
| Iniciativas | 6 |
| Integrantes de iniciativas | 7 |
| Solicitudes de participación | 4 |

Las iniciativas incluyen los niveles de visibilidad Pública, Institucional, Restringida y Privada.

Las solicitudes incluyen los estados Pendiente, Aceptada, Rechazada y Cancelada.

## Endpoints implementados

Todas las rutas utilizan el prefijo `/api`.

### Autenticación

| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/auth/register` | Registrar usuario. |
| POST | `/api/auth/login` | Iniciar sesión. |
| GET | `/api/auth/me` | Consultar usuario autenticado. |
| POST | `/api/auth/logout` | Cerrar sesión. |

### Competencias

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/skills` | Consultar catálogo de competencias. |

### Iniciativas

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/initiatives` | Consultar catálogo con filtros y paginación. |
| GET | `/api/initiatives/{id}` | Consultar una iniciativa. |
| GET | `/api/initiatives/mine` | Consultar iniciativas propias. |
| POST | `/api/initiatives` | Publicar una iniciativa. |
| PUT | `/api/initiatives/{id}` | Actualizar una iniciativa. |
| DELETE | `/api/initiatives/{id}` | Eliminar o archivar una iniciativa. |

### Solicitudes de participación

| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/requests` | Crear una solicitud. |
| GET | `/api/requests/mine` | Consultar solicitudes enviadas. |
| GET | `/api/initiatives/{id}/requests` | Consultar solicitudes recibidas. |
| GET | `/api/requests/{id}` | Consultar una solicitud. |
| PUT | `/api/requests/{id}` | Actualizar una solicitud pendiente. |
| PATCH | `/api/requests/{id}/cancel` | Cancelar una solicitud. |
| PATCH | `/api/requests/{id}/accept` | Aceptar una solicitud. |
| PATCH | `/api/requests/{id}/reject` | Rechazar una solicitud. |

## Decisiones técnicas

### Entity Framework Core

Se utilizó un enfoque Database First, partiendo del esquema relacional desarrollado en la Tarea 3.

Las entidades y el DbContext se generaron mediante scaffolding y posteriormente se ajustó el modelo para representar explícitamente las tablas intermedias de las relaciones muchos a muchos.

Se utilizan consultas LINQ, operaciones asíncronas, filtros y paginación antes de materializar los resultados, carga de relaciones mediante Include y consultas sin seguimiento mediante AsNoTracking cuando corresponde.

Las operaciones de escritura utilizan el seguimiento de cambios de EF Core y SaveChangesAsync. También se utilizan transacciones en operaciones que requieren mantener la consistencia de varias entidades relacionadas.

### Autenticación y seguridad

Las contraseñas se almacenan mediante hashes BCrypt.

La autenticación utiliza tokens opacos generados criptográficamente. El servidor almacena únicamente el hash SHA-256 del token, asociado al usuario y a una fecha de expiración.

Este mecanismo conserva el contrato de autenticación de la API anterior y no requiere una clave de firma JWT, ya que las sesiones se validan directamente contra SQL Server.

Las rutas protegidas utilizan el encabezado:

```http
Authorization: Bearer <token>
```

La API valida la sesión, la propiedad de los recursos y los permisos correspondientes a cada operación.

### CORS

La API permite explícitamente solicitudes desde el origen del cliente React:

```text
http://localhost:5173
```

Se habilitan los métodos GET, POST, PUT, PATCH y DELETE, junto con los encabezados Content-Type y Authorization.

### Compatibilidad con React

No fue necesario modificar el código fuente del cliente React para integrar la nueva API.

El cambio de servidor se realiza mediante la variable de entorno `VITE_API_URL`.

Las funcionalidades ajenas a los recursos seleccionados no forman parte de la implementación final en .NET.

## Pruebas de la entrega final

Se realizaron pruebas HTTP y pruebas funcionales desde el cliente React.

Los archivos de pruebas HTTP se encuentran en:

- [Autenticación](pruebas/entrega3-auth.http)
- [CRUD de iniciativas](pruebas/entrega3-initiatives.http)
- [CRUD de solicitudes](pruebas/entrega3-requests.http)
- [Autorización y visibilidad](pruebas/entrega3-visibility.http)

Estos archivos pueden ejecutarse mediante la extensión REST Client de Visual Studio Code.

Las pruebas incluyen operaciones válidas, autenticación, conflictos de negocio, permisos, filtros, paginación y transiciones de estado de solicitudes.

También se verificó:

- Integración del cliente React con la API .NET.
- Persistencia de datos en SQL Server.
- Reconstrucción de la base de datos desde cero.
- Inicio de sesión con los usuarios de demostración.
- Compilación exitosa del servidor y del cliente.

### Compilación

Desde la raíz del repositorio:

```bash
dotnet build servidor-net/InnovationHubApi.csproj
```

Para compilar el cliente:

```bash
cd cliente
npm run build
```

## Documentación

### Entrega final

- [Respuestas teóricas](docs/respuestas.md)

### Diseño relacional — Tarea 3

- [Modelo relacional](docs/modelo-datos.md)
- [Plan de migración y datos de prueba](docs/plan-migracion.md)
- [Consultas SQL propuestas](docs/consultas.sql)
- [Diseño de rutas de lectura](docs/rutas.md)
- [Investigación sobre EF Core](docs/investigacion-efcore.md)

### Contrato y documentación de API

- [Contrato de API](docs/api-contract.md)
- [Especificación OpenAPI](docs/openapi.json)
- [Colección Postman del servidor anterior](pruebas/InnovationHub.postman_collection.json)

## Ejecución del servidor anterior — Express y MongoDB

La implementación del Avance 2 se conserva en el directorio `servidor/`.

Para ejecutarla, se requiere una instancia de MongoDB accesible desde el equipo.

Instalar las dependencias:

```bash
cd servidor
npm install
```

Crear el archivo local `servidor/dev.env` con la configuración correspondiente:

```env
MONGODB_URI=<cadena-de-conexion>
PORT=3000
DB_NAME=innovation-hub
CLIENT_ORIGIN=http://localhost:5173
```

Si se utiliza MongoDB Atlas, se debe permitir la dirección IP del equipo en Network Access.

Ejecutar el servidor:

```bash
npm run dev
```

Configurar `cliente/.env` para utilizar esta API:

```env
VITE_API_URL=http://localhost:3000/api
```

Los datos de prueba del servidor Express se encuentran documentados en:

- [Datos de prueba de MongoDB](servidor/datos-prueba/README.md)

## Prototipo del Avance 1

El prototipo inicial puede ejecutarse por separado desde la raíz del repositorio:

```bash
npx serve avance1
```
