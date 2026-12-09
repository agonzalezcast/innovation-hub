using System.Data;
using InnovationHubApi.Datos;
using InnovationHubApi.Dtos;
using InnovationHubApi.Modelos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHubApi.Servicios;
public class RequestsService(InnovationHubContext db)
{
    static readonly string[] Statuses = ["Pendiente", "Aceptada", "Rechazada", "Cancelada"];
    static ApiException Error(int status, string code, string message) => new(status, code, message);
    static int Id(string? s) => int.TryParse(s, out var n) && n > 0 ? n : throw Error(400, "VALIDATION_ERROR", "Identificador inválido");
    static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);
    static bool Text(string? s, int min, int max) => s != null && s.Trim().Length >= min && s.Trim().Length <= max;
    static void Validate(string? message, string? role, string? availability)
    {
        if (!Text(message,30,500) || !Text(role,3,60) || !Text(availability,3,60))
            throw Error(400,"VALIDATION_ERROR","Los datos de la solicitud no son válidos");
    }

    /// <summary>Comprueba si un usuario es propietario o integrante de la iniciativa.</summary>
    /// <param name="i">Iniciativa con sus integrantes cargados.</param>
    /// <param name="userId">Identificador del usuario.</param>
    /// <returns>Verdadero si el usuario pertenece al equipo.</returns>
    static bool IsMember(Initiative i, int userId) => i.OwnerId == userId || i.InitiativeMembers.Any(m => m.UserId == userId);

    ///
    /// <summary>Comprueba que el usuario pueda acceder a una iniciativa privada.</summary>
    /// <param name="i">Iniciativa con sus integrantes cargados.</param>
    /// <param name="userId">Identificador del usuario que realiza la consulta.</param>
    static void CheckVisibility(Initiative i, int userId)
    {
        // Una solicitud tampoco debe revelar una iniciativa privada a alguien sin acceso.
        if (i.Visibility == "Privada" && !IsMember(i,userId)) throw Error(404,"NOT_FOUND","Solicitud inexistente");
    }
    static ParticipationRequestDto Represent(Request r) => new(
        r.Id.ToString(), new(r.InitiativeId.ToString(),r.Initiative.Title),
        new(r.RequesterId.ToString(),string.Join(" ",new[]{r.Requester.FirstName,r.Requester.LastName,r.Requester.SecondLastName}.Where(s=>!string.IsNullOrWhiteSpace(s)))),
        r.Message, new(r.MainSkillId.ToString(),r.MainSkill.Name), r.Role,r.Availability,r.Status,Utc(r.CreatedAt),Utc(r.UpdatedAt),r.ResolvedAt is null ? null : Utc(r.ResolvedAt.Value));
    IQueryable<Request> Detailed() => db.Requests.Include(r=>r.Initiative).ThenInclude(i=>i.InitiativeMembers).Include(r=>r.Requester).Include(r=>r.MainSkill).AsSplitQuery();
    async Task<Request> Find(string id) => await Detailed().SingleOrDefaultAsync(r=>r.Id==Id(id)) ?? throw Error(404,"NOT_FOUND","Solicitud inexistente");
    static void Page(string? status, int page, int size)
    {
        if ((status != null && status.Length > 0 && !Statuses.Contains(status)) || page < 1 || size < 1 || size > 100 || (long)(page-1)*size > int.MaxValue)
            throw Error(400,"VALIDATION_ERROR","Filtros o paginación inválidos");
    }
    async Task<PagedResponse<ParticipationRequestDto>> List(IQueryable<Request> query, string? status, int page, int size)
    {
        Page(status,page,size);
        if (!string.IsNullOrEmpty(status)) query=query.Where(r=>r.Status==status);
        var total=await query.CountAsync();
        // Paginamos antes de cargar las relaciones para consultar solo la página solicitada.
        var ids=query.OrderByDescending(r=>r.CreatedAt).ThenByDescending(r=>r.Id).Skip((page-1)*size).Take(size).Select(r=>r.Id);
        var rows=await Detailed().AsNoTracking().Where(r=>ids.Contains(r.Id)).OrderByDescending(r=>r.CreatedAt).ThenByDescending(r=>r.Id).ToListAsync();
        return new(rows.Select(Represent).ToArray(),page,size,total,(int)Math.Ceiling((double)total/size));
    }
    /// <summary>Lista las solicitudes visibles del usuario autenticado.</summary>
    /// <param name="user">Usuario que envió las solicitudes.</param>
    /// <param name="status">Estado opcional para filtrar.</param>
    /// <param name="page">Número de página, desde uno.</param>
    /// <param name="size">Cantidad máxima de solicitudes por página.</param>
    /// <returns>Una página de solicitudes y su total.</returns>
    public Task<PagedResponse<ParticipationRequestDto>> Mine(User user, string? status, int page, int size) =>
        List(db.Requests.Where(r=>r.RequesterId==user.Id && (r.Initiative.Visibility!="Privada" || r.Initiative.OwnerId==user.Id || r.Initiative.InitiativeMembers.Any(m=>m.UserId==user.Id))),status,page,size);
    
    /// <summary>Lista las solicitudes recibidas por una iniciativa del propietario.</summary>
    /// <param name="id">Identificador de la iniciativa.</param>
    /// <param name="user">Usuario autenticado que debe ser propietario.</param>
    /// <param name="status">Estado opcional para filtrar.</param>
    /// <param name="page">Número de página, desde uno.</param>
    /// <param name="size">Cantidad máxima de solicitudes por página.</param>
    /// <returns>Una página de solicitudes y su total.</returns>
    public async Task<PagedResponse<ParticipationRequestDto>> Received(string id, User user, string? status, int page, int size)
    {
        var n=Id(id); var initiative=await db.Initiatives.SingleOrDefaultAsync(i=>i.Id==n) ?? throw Error(404,"NOT_FOUND","Iniciativa inexistente");
        if (initiative.OwnerId!=user.Id) throw Error(403,"FORBIDDEN","Solo el propietario puede consultar las solicitudes");
        return await List(db.Requests.Where(r=>r.InitiativeId==n),status,page,size);
    }
   
    /// <summary>Consulta una solicitud visible para su solicitante o el propietario.</summary>
    /// <param name="id">Identificador de la solicitud.</param>
    /// <param name="user">Usuario que realiza la consulta.</param>
    /// <returns>Los datos de la solicitud.</returns>
    public async Task<ParticipationRequestDto> Get(string id, User user)
    {
        var r=await Find(id);
        if (r.RequesterId!=user.Id && r.Initiative.OwnerId!=user.Id) throw Error(403,"FORBIDDEN","No tiene acceso a esta solicitud");
        CheckVisibility(r.Initiative,user.Id); return Represent(r);
    }
  
    /// <summary>Crea una solicitud pendiente después de validar la iniciativa y el cupo.</summary>
    /// <param name="dto">Datos enviados para solicitar participación.</param>
    /// <param name="user">Usuario solicitante.</param>
    /// <returns>La solicitud creada.</returns>
    public async Task<ParticipationRequestDto> Create(RequestCreateDto dto, User user)
    {
        Validate(dto.Message,dto.Role,dto.Availability); var initiativeId=Id(dto.InitiativeId); var skillId=Id(dto.MainSkillId);
        // La validación de cupo y de solicitudes pendientes debe hacerse junto con la inserción.
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var i=await db.Initiatives.Include(x=>x.InitiativeMembers).Include(x=>x.Skills).SingleOrDefaultAsync(x=>x.Id==initiativeId);
        if (i==null || i.Visibility=="Privada") throw Error(404,"NOT_FOUND","Iniciativa inexistente");
        if (IsMember(i,user.Id)) throw Error(403,"FORBIDDEN","Ya pertenece al equipo");
        if (i.Status is "Borrador" or "Archivada" or "Convertida en proyecto" || i.InitiativeMembers.Count>=i.Capacity) throw Error(409,"CONFLICT","La iniciativa no recibe solicitudes");
        var skill=i.Skills.SingleOrDefault(s=>s.Id==skillId) ?? throw Error(400,"VALIDATION_ERROR","La competencia no corresponde a la iniciativa");
        if (await db.Requests.AnyAsync(r=>r.InitiativeId==initiativeId && r.RequesterId==user.Id && r.Status=="Pendiente")) throw Error(409,"CONFLICT","Ya existe una solicitud pendiente");
        var now=DateTime.UtcNow; var r=new Request {Initiative=i,Requester=user,MainSkill=skill,Message=dto.Message!.Trim(),Role=dto.Role!.Trim(),Availability=dto.Availability!.Trim(),Status="Pendiente",CreatedAt=now,UpdatedAt=now};
        db.Requests.Add(r); await db.SaveChangesAsync(); await tx.CommitAsync(); return Represent(r);
    }
   
    /// <summary>Actualiza una solicitud pendiente del usuario solicitante.</summary>
    /// <param name="id">Identificador de la solicitud.</param>
    /// <param name="dto">Nuevos datos de la solicitud.</param>
    /// <param name="user">Usuario que solicita el cambio.</param>
    /// <returns>La solicitud actualizada.</returns>
    public async Task<ParticipationRequestDto> Update(string id, RequestUpdateDto dto, User user)
    {
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r=await Find(id);
        if (r.RequesterId!=user.Id) throw Error(403,"FORBIDDEN","Solo el solicitante puede modificarla");
        CheckVisibility(r.Initiative,user.Id);
        if (r.Status!="Pendiente") throw Error(409,"CONFLICT","La solicitud ya no está pendiente");
        Validate(dto.Message,dto.Role,dto.Availability); var skillId=Id(dto.MainSkillId);
        var skill=await db.Skills.SingleOrDefaultAsync(s=>s.Id==skillId && s.Initiatives.Any(i=>i.Id==r.InitiativeId)) ?? throw Error(400,"VALIDATION_ERROR","La competencia no corresponde a la iniciativa");
        r.MainSkill=skill; r.Message=dto.Message!.Trim(); r.Role=dto.Role!.Trim(); r.Availability=dto.Availability!.Trim(); r.UpdatedAt=DateTime.UtcNow;
        await db.SaveChangesAsync(); await tx.CommitAsync(); return Represent(r);
    }
   
    /// <summary>Cancela, acepta o rechaza una solicitud pendiente.</summary>
    /// <param name="id">Identificador de la solicitud.</param>
    /// <param name="action">Acción solicitada: cancel, accept o reject.</param>
    /// <param name="user">Usuario que realiza la acción.</param>
    /// <returns>La solicitud con su nuevo estado.</returns>
    public async Task<ParticipationRequestDto> Transition(string id, string action, User user)
    {
        if (action is not ("cancel" or "accept" or "reject")) throw Error(404,"NOT_FOUND","Ruta inexistente");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r=await Find(id); var i=r.Initiative;
        if (action=="cancel" ? r.RequesterId!=user.Id : i.OwnerId!=user.Id) throw Error(403,"FORBIDDEN","No tiene permiso para realizar esta acción");
        if (action=="cancel") CheckVisibility(i,user.Id);
        if (r.Status!="Pendiente") throw Error(409,"CONFLICT","La solicitud ya no está pendiente");
        var now=DateTime.UtcNow;
        if (action=="accept")
        {
            // El propietario cuenta dentro de la capa y no se puede agregar 2 vecess al solicitante.
            if (i.Status is "Borrador" or "Archivada" or "Convertida en proyecto" || i.InitiativeMembers.Count>=i.Capacity || IsMember(i,r.RequesterId)) throw Error(409,"CONFLICT","No se puede incorporar al equipo");
            var position=i.InitiativeMembers.Count==0 ? 0 : i.InitiativeMembers.Max(m=>m.Position)+1;
            i.InitiativeMembers.Add(new InitiativeMember {UserId=r.RequesterId,Role=r.Role,JoinedAt=now,Position=position}); i.UpdatedAt=now;
        }

        // El cambio de estado y la incorposracion al equipo se guardan en la misma transaccion.
        r.Status=action switch {"cancel"=>"Cancelada", "accept"=>"Aceptada", _=>"Rechazada"}; r.UpdatedAt=now; r.ResolvedAt=action=="cancel" ? null : now;
        await db.SaveChangesAsync(); await tx.CommitAsync(); return Represent(r);
    }
}
