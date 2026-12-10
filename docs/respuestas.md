
# Documento de respuestas — Entrega final

## Pregunta 1. Arquitectura

El servidor .NET de Innovation Hub está organizado en capas que separan la recepción de peticiones HTTP, las reglas de negocio y el acceso a la base de datos. Para explicar su funcionamiento se utiliza como ejemplo la creación de una solicitud de participación mediante `POST /api/requests`.

### Controlador

**Archivo:** `servidor-net/Controllers/RequestsController.cs`

```csharp
[HttpPost("api/requests")] public async Task<IActionResult> Create(RequestCreateDto dto) => StatusCode(201,await service.Create(dto,(await auth.CurrentAsync(Request.Headers.Authorization))!));
```

Cuando el usuario envía una solicitud desde React, ASP.NET Core identifica el método HTTP y la ruta correspondiente. El cuerpo JSON se convierte en un objeto `RequestCreateDto`.

El controlador utiliza `AuthService` para validar el token enviado en el encabezado Authorization y obtener el usuario autenticado. Después llama al método `Create` de `RequestsService`, pasando los datos de la solicitud y el usuario. El controlador no realiza consultas directamente a SQL Server.

### DTO de entrada

**Archivo:** `servidor-net/Dtos/RequestDtos.cs`

```csharp
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record RequestCreateDto(string? InitiativeId, string? MainSkillId, string? Message, string? Role, string? Availability);
```

El DTO define los datos que el cliente puede enviar. No incluye el identificador del solicitante, el estado ni las fechas, porque estos valores son determinados por el servidor. El atributo JsonUnmappedMemberHandling impide recibir propiedades que no estén definidas en el DTO.

### Servicio

**Archivo:** `servidor-net/Servicios/RequestsService.cs`

```csharp
Validate(dto.Message,dto.Role,dto.Availability); var initiativeId=Id(dto.InitiativeId); var skillId=Id(dto.MainSkillId);
```

El servicio valida los datos recibidos, consulta la iniciativa mediante Entity Framework Core y comprueba su visibilidad, disponibilidad de cupos, competencias requeridas y ausencia de solicitudes pendientes duplicadas.

Una vez superadas las validaciones, crea la entidad y guarda los datos:

```csharp
var now=DateTime.UtcNow; var r=new Request {Initiative=i,Requester=user,MainSkill=skill,Message=dto.Message!.Trim(),Role=dto.Role!.Trim(),Availability=dto.Availability!.Trim(),Status="Pendiente",CreatedAt=now,UpdatedAt=now};
db.Requests.Add(r); await db.SaveChangesAsync(); await tx.CommitAsync(); return Represent(r);
```

El servicio asigna automáticamente el usuario autenticado, el estado inicial y las fechas. La operación se realiza dentro de una transacción para mantener la consistencia entre las validaciones y la inserción.

### Entidad y DbContext

**Archivo:** `servidor-net/Modelos/Request.cs`

Fragmento de la entidad:

```csharp
public int Id { get; set; }

public int InitiativeId { get; set; }

public int RequesterId { get; set; }

public int MainSkillId { get; set; }
```

La entidad Request representa los datos almacenados en la tabla Requests. Sus propiedades incluyen las claves foráneas que relacionan la solicitud con la iniciativa, el usuario y la competencia.

El servicio utiliza InnovationHubContext para acceder a las entidades. Al ejecutar `db.Requests.Add(r)`, EF Core registra la nueva entidad como pendiente de inserción. Cuando se llama a `SaveChangesAsync`, EF Core genera y ejecuta la instrucción INSERT correspondiente en SQL Server.

### DTO de salida y respuesta

**Archivo:** `servidor-net/Dtos/RequestDtos.cs`

```csharp
public record ParticipationRequestDto(string Id, InitiativeReferenceDto Initiative, PersonDto Requester, string Message, SkillDto MainSkill, string Role, string Availability, string Status, DateTime CreatedAt, DateTime UpdatedAt, DateTime? ResolvedAt);
```

Después de guardar la solicitud, el método `Represent` del servicio convierte la entidad en un DTO de salida que contiene únicamente los datos establecidos en el contrato de la API.

El controlador recibe este DTO y devuelve una respuesta HTTP 201 (Created). ASP.NET Core serializa el objeto a JSON y lo envía al cliente React.

Si alguna validación falla, el servicio genera una excepción que es procesada por el manejador de errores configurado en Program.cs, devolviendo el código HTTP y el formato de error correspondiente.

Esta separación permite que cada componente tenga una responsabilidad específica y facilita el mantenimiento del servidor sin modificar el cliente ni el contrato de la API.



## Pregunta 2. Entity Framework

Entity Framework Core permite trabajar con las tablas de SQL Server mediante objetos de C#, utilizando LINQ para realizar consultas y el seguimiento de cambios para persistir las modificaciones. Como ejemplo se utiliza la relación entre iniciativas y solicitudes de participación.

### Relación en SQL Server

**Archivo:** `servidor-net/sql/01-esquema.sql`

Fragmento de la definición de la tabla Requests:

```sql
InitiativeId int NOT NULL,
```

```sql
CONSTRAINT FK_Requests_Initiatives FOREIGN KEY (InitiativeId) REFERENCES innovation_hub.dbo.Initiatives(Id),
```

Esta llave foránea establece una relación de uno a muchos. Una iniciativa puede recibir varias solicitudes, pero cada solicitud pertenece a una única iniciativa. SQL Server garantiza la integridad referencial, impidiendo registrar una solicitud asociada a una iniciativa inexistente.

### Representación mediante entidades

**Archivo:** `servidor-net/Modelos/Request.cs`

```csharp
public int InitiativeId { get; set; }

public virtual Initiative Initiative { get; set; } = null!;
```

**Archivo:** `servidor-net/Modelos/Initiative.cs`

```csharp
public virtual ICollection<Request> Requests { get; set; } = new List<Request>();
```

La entidad Request contiene la llave foránea InitiativeId y una propiedad de navegación hacia Initiative. Por su parte, Initiative contiene una colección de solicitudes, lo que permite representar la relación en ambas direcciones mediante objetos de C#.

### Configuración en el DbContext

**Archivo:** `servidor-net/Datos/InnovationHubContext.cs`

```csharp
entity.HasOne(d => d.Initiative).WithMany(p => p.Requests)
    .HasForeignKey(d => d.InitiativeId)
    .OnDelete(DeleteBehavior.ClientSetNull)
    .HasConstraintName("FK_Requests_Initiatives");
```

HasOne y WithMany indican que cada solicitud tiene una iniciativa y que cada iniciativa puede tener múltiples solicitudes. HasForeignKey identifica la propiedad que representa la llave foránea.

Esta configuración permite que EF Core conozca la relación entre ambas entidades y pueda utilizarla al generar consultas SQL.

### Consulta utilizando Entity Framework

**Archivo:** `servidor-net/Servicios/RequestsService.cs`

```csharp
IQueryable<Request> Detailed() => db.Requests.Include(r=>r.Initiative).ThenInclude(i=>i.InitiativeMembers).Include(r=>r.Requester).Include(r=>r.MainSkill).AsSplitQuery();

async Task<Request> Find(string id) => await Detailed().SingleOrDefaultAsync(r=>r.Id==Id(id)) ?? throw Error(404,"NOT_FOUND","Solicitud inexistente");
```

El método Detailed construye una consulta que incluye la iniciativa asociada, sus integrantes, el solicitante y la competencia principal.

Include permite cargar entidades relacionadas y ThenInclude permite continuar navegando hacia otras relaciones. AsSplitQuery permite dividir la carga de colecciones relacionadas en varias consultas SQL, evitando la multiplicación innecesaria de filas.

La consulta no se ejecuta al construir el IQueryable, sino cuando se llama a SingleOrDefaultAsync.

De forma simplificada, una parte del SQL equivalente sería:

```sql
SELECT r.*, i.*
FROM Requests AS r
INNER JOIN Initiatives AS i
    ON r.InitiativeId = i.Id
WHERE r.Id = @id;
```

EF Core genera las instrucciones SQL y los parámetros necesarios. La consulta real también incluye las relaciones con usuarios y competencias, además de una consulta adicional para cargar los integrantes de la iniciativa.

### Modificación de datos y seguimiento de cambios

**Archivo:** `servidor-net/Servicios/RequestsService.cs`

En el método Transition, al aceptar una solicitud, se incorpora al solicitante como integrante de la iniciativa:

```csharp
i.InitiativeMembers.Add(new InitiativeMember {UserId=r.RequesterId,Role=r.Role,JoinedAt=now,Position=position}); i.UpdatedAt=now;
```

Posteriormente se modifica el estado de la solicitud y se guardan los cambios:

```csharp
r.Status=action switch {"cancel"=>"Cancelada", "accept"=>"Aceptada", _=>"Rechazada"}; r.UpdatedAt=now; r.ResolvedAt=action=="cancel" ? null : now;
await db.SaveChangesAsync(); await tx.CommitAsync(); return Represent(r);
```

Las entidades recuperadas mediante Find están bajo el seguimiento de cambios de EF Core, ya que la consulta no utiliza AsNoTracking.

El Change Tracker conserva información sobre los valores originales de las entidades. Cuando se modifican sus propiedades o se agregan nuevas entidades a una colección relacionada, EF Core puede detectar estos cambios.

Al ejecutar SaveChangesAsync, EF Core identifica las entidades nuevas y las propiedades modificadas, generando las instrucciones INSERT y UPDATE necesarias. En este caso, inserta al nuevo integrante y actualiza la solicitud y la fecha de modificación de la iniciativa.

Finalmente, CommitAsync confirma la transacción. Esto garantiza que la aceptación de la solicitud y la incorporación del integrante se realicen como una operación conjunta, evitando inconsistencias entre ambas tablas.



## Pregunta 3. DTO

Los DTO (Data Transfer Objects) son objetos utilizados para definir la información que se intercambia entre el cliente y el servidor, independientemente de cómo se almacenan los datos en la base de datos.

En Innovation Hub se utilizan DTO de entrada y de salida para controlar los datos que recibe y devuelve la API. Como ejemplo se utiliza la ruta de registro de usuarios `POST /api/auth/register`.

### Entidad

**Archivo:** `servidor-net/Modelos/User.cs`

Fragmento de la entidad User:

```csharp
public int Id { get; set; }

public string FirstName { get; set; } = null!;

public string LastName { get; set; } = null!;

public string SecondLastName { get; set; } = null!;

public string Email { get; set; } = null!;

public string PasswordHash { get; set; } = null!;
```

La entidad User representa la información almacenada en la tabla Users. Además de los datos personales, contiene información interna como el hash de la contraseña, el estado de la cuenta, las fechas de creación y actualización y las propiedades de navegación hacia otras entidades.

### DTO de entrada

**Archivo:** `servidor-net/Dtos/AuthDtos.cs`

```csharp
public record RegisterDto(string? FirstName, string? LastName, string? SecondLastName, string? Email, string? Password, string? PasswordConfirmation, string? MemberType, string? Career, bool AcceptTerms);
```

RegisterDto contiene únicamente los datos necesarios para registrar un usuario.

PasswordConfirmation y AcceptTerms son campos utilizados para validar el formulario, pero no se almacenan como columnas en la tabla Users.

El DTO tampoco permite que el cliente determine directamente el identificador del usuario, el estado de la cuenta, las fechas de creación y actualización o el hash de la contraseña. Estos valores son generados o asignados por el servidor y la base de datos.

### DTO de salida

**Archivo:** `servidor-net/Dtos/AuthDtos.cs`

```csharp
public record UserSelfDto(string Id, string FullName, string MemberType, string Career, string Description, IReadOnlyList<SkillDto> Skills, IReadOnlyList<string> Interests, string Availability, string? PortfolioUrl, string FirstName, string LastName, string SecondLastName, string Email, bool Active, DateTime CreatedAt, DateTime UpdatedAt);
```

UserSelfDto define la información que recibe el usuario después del registro.

A diferencia de la entidad, no contiene PasswordHash ni las propiedades de navegación completas. También incorpora información que se construye a partir de otros datos, como FullName, Skills e Interests.

### Diferencias entre la entidad y los DTO

| Campo | Entidad User | RegisterDto | UserSelfDto |
|---|---|---|---|
| Id | int | No | string |
| FirstName, LastName, SecondLastName | Sí | Sí | Sí |
| Email | Sí | Sí | Sí |
| MemberType y Career | Sí | Sí | Sí |
| Password | No | Sí | No |
| PasswordConfirmation | No | Sí | No |
| AcceptTerms | No | Sí | No |
| PasswordHash | Sí | No | No |
| FullName | No | No | Sí |
| Description, Availability y PortfolioUrl | Sí | No | Sí |
| Active, CreatedAt y UpdatedAt | Sí | No | Sí |
| Skills | Colección de entidades | No | Lista de DTO |
| Interests | Relación UserInterests | No | Lista de strings |
| Sessions | Colección de entidades | No | No |

El identificador se almacena como un entero en SQL Server, pero se devuelve como string para mantener la compatibilidad con el contrato de la API utilizado por el cliente React.

### Conversión entre DTO y entidad

**Archivo:** `servidor-net/Servicios/AuthService.cs`

En el método RegisterAsync se convierte la información del DTO de entrada en una entidad User:

```csharp
var user = new User { FirstName=d.FirstName!.Trim(), LastName=d.LastName!.Trim(), SecondLastName=d.SecondLastName?.Trim() ?? "", Email=email, PasswordHash=BCrypt.Net.BCrypt.HashPassword(d.Password, 12), MemberType=d.MemberType!, Career=d.Career!.Trim(), Description="", Availability="", Active=true, CreatedAt=now, UpdatedAt=now };
db.Users.Add(user);
await db.SaveChangesAsync();
return await RepresentAsync(user);
```

El servicio crea la entidad utilizando los datos previamente validados. La contraseña se transforma en un hash mediante BCrypt antes de almacenarse y se asignan los valores iniciales de la cuenta.

Después de guardar el usuario, se llama al método RepresentAsync, encargado de convertir la entidad en el DTO de salida.

```csharp
public async Task<UserSelfDto> RepresentAsync(User u)
{
    var skills = await db.Users.Where(x => x.Id == u.Id).SelectMany(x => x.Skills).OrderBy(x => x.Name).Select(x => new SkillDto(x.Id.ToString(), x.Name)).ToListAsync();
    var interests = await db.UserInterests.Where(x => x.UserId == u.Id).OrderBy(x => x.Position).Select(x => x.Value).ToListAsync();
    return new(u.Id.ToString(), string.Join(" ", new[] { u.FirstName, u.LastName, u.SecondLastName }.Where(x => !string.IsNullOrWhiteSpace(x))), u.MemberType, u.Career, u.Description, skills, interests, u.Availability, u.PortfolioUrl, u.FirstName, u.LastName, u.SecondLastName, u.Email, u.Active, DateTime.SpecifyKind(u.CreatedAt, DateTimeKind.Utc), DateTime.SpecifyKind(u.UpdatedAt, DateTimeKind.Utc));
}
```

Este método consulta las competencias y los intereses del usuario, construye su nombre completo y selecciona los campos que se incluirán en la respuesta.

Finalmente, el controlador devuelve el DTO con el código HTTP 201.

**Archivo:** `servidor-net/Controllers/AuthController.cs`

```csharp
[HttpPost("register")] public async Task<IActionResult> Register(RegisterDto dto) => StatusCode(201, await auth.RegisterAsync(dto));
```

### Problemas de devolver directamente la entidad

Si la API devolviera directamente la entidad User, podría exponer información sensible como PasswordHash. Aunque la contraseña se encuentre protegida mediante un hash, este no debe ser enviado al cliente, ya que podría utilizarse para intentar descubrir la contraseña mediante ataques fuera del servidor.

También podrían exponerse propiedades de navegación y datos relacionados innecesarios, aumentar el tamaño de las respuestas o producir referencias circulares durante la serialización a JSON.

Además, el cliente quedaría acoplado a la estructura interna de la base de datos. Cualquier modificación en las entidades podría afectar el contrato de la API.

El uso de DTO permite separar la persistencia de datos de la comunicación HTTP, proteger información sensible y mantener la compatibilidad con el cliente React.




## Pregunta 4. Records

En Innovation Hub se utilizan records de C# para definir los DTO de entrada y salida de la API, mientras que las entidades utilizadas por Entity Framework Core se representan mediante clases.

### Records utilizados en el proyecto

**Archivo:** `servidor-net/Dtos/RequestDtos.cs`

DTO de entrada para crear una solicitud de participación:

```csharp
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record RequestCreateDto(string? InitiativeId, string? MainSkillId, string? Message, string? Role, string? Availability);
```

DTO de salida para representar una solicitud de participación:

```csharp
public record ParticipationRequestDto(string Id, InitiativeReferenceDto Initiative, PersonDto Requester, string Message, SkillDto MainSkill, string Role, string Availability, string Status, DateTime CreatedAt, DateTime UpdatedAt, DateTime? ResolvedAt);
```

Ambos records tienen como finalidad transportar información entre el cliente y el servidor. RequestCreateDto representa los datos recibidos al crear una solicitud, mientras que ParticipationRequestDto representa los datos que devuelve la API.

### ¿Por qué utilizar record en lugar de class?

Los records permiten definir objetos destinados principalmente a almacenar y transportar datos mediante una sintaxis más compacta.

En estos casos no se necesita implementar comportamiento complejo ni modificar constantemente las propiedades de los objetos. Los DTO representan los datos recibidos en una petición o los datos que se enviarán como respuesta.

Otra característica de los records es que proporcionan igualdad basada en valores. Dos instancias del mismo tipo de record pueden considerarse iguales si sus propiedades contienen valores iguales, mientras que las clases convencionales utilizan igualdad por referencia de manera predeterminada.

Aunque también sería posible implementar los DTO mediante clases, los records permiten reducir la cantidad de código repetitivo.

### Inmutabilidad

Los records posicionales utilizados en el proyecto generan propiedades con accesores get e init. Esto significa que sus propiedades pueden recibir valores durante la construcción o inicialización del objeto, pero no pueden reasignarse directamente después.

Esta característica resulta conveniente para los DTO porque permite representar los datos de una petición o respuesta sin modificar accidentalmente sus propiedades durante el procesamiento.

Sin embargo, la inmutabilidad no es absoluta. Si un record contiene una referencia a un objeto mutable, el contenido de ese objeto podría modificarse. Por lo tanto, los records posicionales proporcionan una inmutabilidad superficial.

### Código generado por el compilador

A partir de una declaración posicional como RequestCreateDto, el compilador de C# genera automáticamente:

- Un constructor que recibe los parámetros declarados.
- Propiedades públicas con accesores get e init.
- Métodos de comparación por valor, incluyendo Equals y GetHashCode.
- Una implementación de ToString que muestra los valores de sus propiedades.
- Un método Deconstruct para extraer los valores de sus propiedades posicionales.
- Los mecanismos necesarios para crear copias mediante expresiones with.

Esto permite definir DTO completos sin escribir manualmente sus constructores, propiedades y métodos de comparación.

### ¿Por qué las entidades de EF Core no se declaran como records?

**Archivo:** `servidor-net/Modelos/Request.cs`

Fragmento de la entidad Request:

```csharp
public partial class Request
{
    public int Id { get; set; }

    public int InitiativeId { get; set; }

    public int RequesterId { get; set; }

    public int MainSkillId { get; set; }

    public string Message { get; set; } = null!;

    public string Role { get; set; } = null!;

    public string Availability { get; set; } = null!;

    public string Status { get; set; } = null!;
```

Las entidades representan registros de la base de datos que pueden modificarse durante las operaciones del sistema. Por esta razón, sus propiedades utilizan get y set, permitiendo actualizar sus valores después de crear o recuperar una instancia.

Por ejemplo, al aceptar, rechazar o cancelar una solicitud, el servicio modifica directamente las propiedades de la entidad.

**Archivo:** `servidor-net/Servicios/RequestsService.cs`

```csharp
r.Status=action switch {"cancel"=>"Cancelada", "accept"=>"Aceptada", _=>"Rechazada"}; r.UpdatedAt=now; r.ResolvedAt=action=="cancel" ? null : now;
await db.SaveChangesAsync(); await tx.CommitAsync(); return Represent(r);
```

Entity Framework Core realiza el seguimiento de las entidades recuperadas y detecta las modificaciones realizadas sobre ellas para generar las instrucciones SQL correspondientes.

Además, EF Core trabaja con la identidad de las entidades y utiliza igualdad por referencia para distinguir sus instancias. La igualdad por valor que proporcionan los records no resulta conveniente para este propósito.

Por lo tanto, aunque técnicamente es posible definir records con propiedades modificables, las clases convencionales son más apropiadas para las entidades de este proyecto.

En conclusión, los records se utilizan para representar los datos que se intercambian mediante la API, mientras que las clases representan entidades persistentes cuyo estado puede cambiar durante la ejecución del sistema.



## Pregunta 5. Comparación de los dos servidores y de las dos bases de datos

En el Avance 2 de Innovation Hub se utilizó un servidor Express con MongoDB. Para la entrega final se implementó un servidor ASP.NET Core con Entity Framework Core y SQL Server, manteniendo el contrato de la API y la compatibilidad con el cliente React.

Para comparar ambas implementaciones se utiliza la operación de aceptar una solicitud de participación mediante `PATCH /api/requests/{id}/accept`.

### Implementación en Express y MongoDB

**Archivo:** `servidor/src/routes/requests.js`

Fragmento correspondiente a la incorporación de un integrante:

```javascript
await iniciativas.updateOne({ _id: iniciativa._id }, {
  $push: { members: { userId: solicitud.requesterId, role: solicitud.role, joinedAt: fecha } },
  $set: { updatedAt: fecha }
}, { session: sesion });
```

Fragmento correspondiente a la actualización de la solicitud:

```javascript
const estado = { cancel: 'Cancelada', accept: 'Aceptada', reject: 'Rechazada' }[accion];
const cambios = { status: estado, updatedAt: fecha, resolvedAt: accion === 'cancel' ? null : fecha };
const actualizado = await solicitudes.updateOne({ _id: id, status: 'Pendiente' }, { $set: cambios }, { session: sesion });
if (!actualizado.matchedCount) throw error(409, 'La solicitud ya cambió');
```

En Express se utilizan directamente las operaciones proporcionadas por el controlador de MongoDB. El programador debe indicar qué documento actualizar, cuáles propiedades modificar mediante $set y cuáles elementos agregar a un arreglo mediante $push.

También se debe comprobar el resultado de la actualización mediante matchedCount y construir manualmente la representación actualizada de la solicitud.

### Implementación en ASP.NET Core y Entity Framework

**Archivo:** `servidor-net/Servicios/RequestsService.cs`

Fragmento correspondiente a la incorporación de un integrante:

```csharp
var position=i.InitiativeMembers.Count==0 ? 0 : i.InitiativeMembers.Max(m=>m.Position)+1;
i.InitiativeMembers.Add(new InitiativeMember {UserId=r.RequesterId,Role=r.Role,JoinedAt=now,Position=position}); i.UpdatedAt=now;
```

Fragmento correspondiente a la actualización de la solicitud:

```csharp
r.Status=action switch {"cancel"=>"Cancelada", "accept"=>"Aceptada", _=>"Rechazada"}; r.UpdatedAt=now; r.ResolvedAt=action=="cancel" ? null : now;
await db.SaveChangesAsync(); await tx.CommitAsync(); return Represent(r);
```

En ASP.NET Core se trabaja directamente con las entidades recuperadas mediante EF Core. En lugar de indicar manualmente las operaciones de actualización, se modifican las propiedades de los objetos y se agrega una nueva entidad a la colección InitiativeMembers.

Entity Framework realiza el seguimiento de estos cambios y genera las instrucciones INSERT y UPDATE necesarias al ejecutar SaveChangesAsync.

En ambas implementaciones se utilizan transacciones para garantizar que la incorporación del integrante y el cambio de estado de la solicitud se realicen conjuntamente.

### Comparación de los servidores

| Aspecto | Express | ASP.NET Core |
|---|---|---|
| Recepción de peticiones | Router de Express | Controladores y atributos HTTP |
| Datos de entrada | Objetos obtenidos de req.body | DTO tipado mediante model binding |
| Acceso a datos | Controlador de MongoDB | Entity Framework Core |
| Modificación de datos | updateOne, $set y $push | Modificación de entidades y SaveChangesAsync |
| Datos relacionados | Consultas adicionales o $lookup | Propiedades de navegación e Include |
| Respuestas | Objetos JavaScript y res.json | DTO e IActionResult |
| Tipado | Dinámico | Estático |

ASP.NET Core automatiza la conversión del cuerpo JSON en objetos tipados. Entity Framework también automatiza la traducción de consultas LINQ a SQL, la materialización de entidades y el seguimiento de cambios.

En Express estas operaciones requieren una intervención más explícita del programador. Sin embargo, las reglas de negocio, las validaciones, la autorización y la selección de los datos que se devuelven siguen siendo responsabilidades del desarrollador en ambos servidores.

### Representación de las relaciones en MongoDB y SQL Server

En MongoDB, los integrantes de una iniciativa se almacenan como documentos incrustados dentro del arreglo members del documento de la iniciativa.

Cada integrante contiene una referencia userId al documento del usuario, además de su rol y fecha de incorporación. Esto permite consultar los datos de la iniciativa y sus integrantes mediante la lectura de un mismo documento, aunque para obtener información adicional del usuario se requiere consultar la colección users.

En SQL Server, esta relación se representa mediante la tabla intermedia InitiativeMembers.

**Archivo:** `servidor-net/sql/01-esquema.sql`

```sql
CREATE TABLE innovation_hub.dbo.InitiativeMembers (
    InitiativeId int NOT NULL,
    UserId int NOT NULL,
    [Role] nvarchar(60) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    JoinedAt datetime2(3) NOT NULL,
    Position int NOT NULL,
    CONSTRAINT PK_InitiativeMembers PRIMARY KEY (InitiativeId,UserId),
    CONSTRAINT UQ_InitiativeMembers_Position UNIQUE (InitiativeId,Position),
    CONSTRAINT FK_InitiativeMembers_Initiatives FOREIGN KEY (InitiativeId) REFERENCES innovation_hub.dbo.Initiatives(Id),
    CONSTRAINT FK_InitiativeMembers_Users FOREIGN KEY (UserId) REFERENCES innovation_hub.dbo.Users(Id)
);
```

Esta tabla representa una relación de muchos a muchos, ya que una iniciativa puede tener varios integrantes y un usuario puede participar en diferentes iniciativas.

La llave primaria compuesta por InitiativeId y UserId evita que un usuario aparezca más de una vez como integrante de la misma iniciativa. Las llaves foráneas garantizan que tanto la iniciativa como el usuario existan en sus respectivas tablas.

También se incorpora Position para conservar el orden de los integrantes, que anteriormente estaba determinado por su posición dentro del arreglo de MongoDB.

### Ventajas y desventajas de cada base de datos

| MongoDB | SQL Server |
|---|---|
| Permite estructuras de documentos flexibles. | Utiliza un esquema relacional definido. |
| Facilita almacenar información relacionada dentro de un mismo documento. | Permite normalizar los datos y separar las relaciones en tablas. |
| Puede reducir las consultas necesarias cuando se utilizan documentos incrustados. | Puede requerir JOIN para recuperar información de varias tablas. |
| La integridad entre referencias de distintas colecciones debe controlarse principalmente desde la aplicación. | Las llaves foráneas y restricciones garantizan la integridad referencial desde la base de datos. |
| Facilita modificar la estructura de los documentos. | Los cambios estructurales pueden requerir modificaciones del esquema o migraciones. |

Con MongoDB se obtuvo mayor flexibilidad para representar las iniciativas y sus integrantes dentro de un mismo documento. Sin embargo, fue necesario controlar desde la aplicación la consistencia de las referencias entre colecciones.

Con SQL Server se ganó una estructura más definida, integridad referencial y restricciones que permiten garantizar la consistencia de los datos. A cambio, fue necesario crear tablas adicionales, definir relaciones y realizar consultas entre ellas.

En conclusión, ambas tecnologías permiten implementar las funcionalidades de Innovation Hub. La migración a ASP.NET Core y SQL Server permitió aprovechar el tipado de C#, las relaciones del modelo relacional y las funcionalidades de Entity Framework, conservando la comunicación con el cliente React mediante el mismo contrato de la API.
