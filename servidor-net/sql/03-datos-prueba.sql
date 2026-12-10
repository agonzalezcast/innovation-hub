
USE innovation_hub;
GO

SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @PasswordHash nvarchar(255) = N'$2a$12$WyxlWOsUJyy3MsGXpFVTiuhqJc.IEwCxEtXkqX0anAm73i2BLEH/G'; -- Hash BCrypt para la contraseña 'Password123!'
DECLARE @Now datetime2(3) = SYSUTCDATETIME();

-- Validar que se haya configurado un hash BCrypt.
IF LEN(@PasswordHash) <> 60
    THROW 50001, 'Configure un hash BCrypt valido.', 1;

-- 1. Usuarios

INSERT INTO dbo.Users (
    FirstName, LastName, SecondLastName,
    Email, PasswordHash, MemberType, Career,
    Description, Availability, PortfolioUrl,
    Active, CreatedAt, UpdatedAt
)
SELECT
    u.FirstName, u.LastName, u.SecondLastName,
    u.Email, @PasswordHash, u.MemberType, u.Career,
    u.Description, u.Availability, NULL,
    1, @Now, @Now
FROM (VALUES
    (
        N'Laura', N'Méndez', N'Rojas',
        N'laura@example.com', N'Estudiante',
        N'Ingeniería en Desarrollo de Software',
        N'Interesada en desarrollo web y educación.',
        N'15 horas semanales'
    ),
    (
        N'Diego', N'Vargas', N'Mora',
        N'diego@example.com', N'Estudiante',
        N'Ingeniería en Desarrollo de Software',
        N'Interesado en programación y sostenibilidad.',
        N'20 horas semanales'
    ),
    (
        N'Sofía', N'Castro', N'Solano',
        N'sofia@example.com', N'Docente',
        N'Educación',
        N'Docente interesada en innovación educativa.',
        N'10 horas semanales'
    ),
    (
        N'Andrés', N'Ramírez', N'Vega',
        N'andres@example.com', N'Administrativo',
        N'Administración',
        N'Interesado en gestión de proyectos y recursos.',
        N'12 horas semanales'
    )
) AS u (
    FirstName, LastName, SecondLastName,
    Email, MemberType, Career,
    Description, Availability
)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Users
    WHERE Email = u.Email
);

DECLARE @Laura int = (
    SELECT Id FROM dbo.Users
    WHERE Email = N'laura@example.com'
);

DECLARE @Diego int = (
    SELECT Id FROM dbo.Users
    WHERE Email = N'diego@example.com'
);

DECLARE @Sofia int = (
    SELECT Id FROM dbo.Users
    WHERE Email = N'sofia@example.com'
);

DECLARE @Andres int = (
    SELECT Id FROM dbo.Users
    WHERE Email = N'andres@example.com'
);

-- 2. Competencias

DECLARE @Programacion int = (
    SELECT Id FROM dbo.Skills WHERE Name = N'Programación'
);

DECLARE @Diseno int = (
    SELECT Id FROM dbo.Skills WHERE Name = N'Diseño'
);

DECLARE @Investigacion int = (
    SELECT Id FROM dbo.Skills WHERE Name = N'Investigación'
);

DECLARE @Educacion int = (
    SELECT Id FROM dbo.Skills WHERE Name = N'Educación'
);

DECLARE @Gestion int = (
    SELECT Id FROM dbo.Skills WHERE Name = N'Gestión'
);

-- Competencias asociadas a los usuarios.

INSERT INTO dbo.UserSkills (UserId, SkillId)
SELECT v.UserId, v.SkillId
FROM (VALUES
    (@Laura, @Programacion),
    (@Laura, @Diseno),
    (@Diego, @Programacion),
    (@Diego, @Investigacion),
    (@Sofia, @Educacion),
    (@Sofia, @Investigacion),
    (@Andres, @Gestion)
) AS v (UserId, SkillId)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.UserSkills s
    WHERE s.UserId = v.UserId
      AND s.SkillId = v.SkillId
);

-- 3. Iniciativas

INSERT INTO dbo.Initiatives (
    Title, TitleKey, Type, Summary, Description,
    Problem, Beneficiaries, Category, Capacity,
    Visibility, Status, OwnerId,
    PublishedAt, CreatedAt, UpdatedAt
)
SELECT
    i.Title, LOWER(i.Title), i.Type,
    i.Summary, i.Description,
    i.Problem, i.Beneficiaries,
    i.Category, i.Capacity, i.Visibility,
    N'Publicada', i.OwnerId,
    @Now, @Now, @Now
FROM (VALUES
    (
        N'Plataforma de tutorías universitarias',
        N'Idea',
        N'Plataforma para conectar estudiantes con tutores universitarios.',
        N'Desarrollar una aplicación web para organizar tutorías y facilitar el intercambio de conocimientos entre estudiantes.',
        N'Dificultad para encontrar apoyo académico.',
        N'Estudiantes universitarios.',
        N'Educación', 5, N'Pública', @Laura
    ),
    (
        N'Sistema de reciclaje inteligente',
        N'Reto',
        N'Sistema para mejorar la gestión de residuos reciclables.',
        N'Crear una plataforma que permita registrar materiales reciclables y organizar campañas ambientales.',
        N'Gestión ineficiente de residuos reciclables.',
        N'Comunidad universitaria.',
        N'Sostenibilidad', 6, N'Pública', @Diego
    ),
    (
        N'Biblioteca digital colaborativa',
        N'Idea',
        N'Espacio digital para compartir recursos académicos.',
        N'Desarrollar una biblioteca digital donde los estudiantes puedan compartir materiales y recursos educativos.',
        N'Dificultad para localizar recursos académicos.',
        N'Estudiantes y docentes.',
        N'Tecnología', 4, N'Pública', @Sofia
    ),
    (
        N'Red de mentoría profesional',
        N'Necesidad',
        N'Red de apoyo para el desarrollo profesional universitario.',
        N'Crear una red institucional que conecte estudiantes con mentores para orientar su desarrollo profesional.',
        N'Falta de orientación profesional.',
        N'Estudiantes próximos a graduarse.',
        N'Educación', 8, N'Institucional', @Andres
    ),
    (
        N'Laboratorio de innovación educativa',
        N'Reto',
        N'Investigación de nuevas metodologías de enseñanza.',
        N'Diseñar y evaluar herramientas tecnológicas para mejorar los procesos de enseñanza y aprendizaje.',
        N'Necesidad de actualizar metodologías educativas.',
        N'Docentes y estudiantes.',
        N'Educación', 5, N'Restringida', @Sofia
    ),
    (
        N'Sistema de gestión de recursos internos',
        N'Necesidad',
        N'Optimización de recursos administrativos institucionales.',
        N'Desarrollar una herramienta interna para organizar recursos, solicitudes y actividades administrativas.',
        N'Procesos administrativos dispersos.',
        N'Personal administrativo.',
        N'Tecnología', 4, N'Privada', @Andres
    )
) AS i (
    Title, Type, Summary, Description,
    Problem, Beneficiaries, Category,
    Capacity, Visibility, OwnerId
)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Initiatives
    WHERE TitleKey = LOWER(i.Title)
);

-- Obtener identificadores de las iniciativas.

DECLARE @Tutorias int = (
    SELECT Id FROM dbo.Initiatives
    WHERE TitleKey = N'plataforma de tutorías universitarias'
);

DECLARE @Reciclaje int = (
    SELECT Id FROM dbo.Initiatives
    WHERE TitleKey = N'sistema de reciclaje inteligente'
);

DECLARE @Biblioteca int = (
    SELECT Id FROM dbo.Initiatives
    WHERE TitleKey = N'biblioteca digital colaborativa'
);

DECLARE @Mentoria int = (
    SELECT Id FROM dbo.Initiatives
    WHERE TitleKey = N'red de mentoría profesional'
);

DECLARE @Laboratorio int = (
    SELECT Id FROM dbo.Initiatives
    WHERE TitleKey = N'laboratorio de innovación educativa'
);

DECLARE @Recursos int = (
    SELECT Id FROM dbo.Initiatives
    WHERE TitleKey = N'sistema de gestión de recursos internos'
);

-- 4. Competencias de las iniciativas

INSERT INTO dbo.InitiativeSkills (InitiativeId, SkillId)
SELECT v.InitiativeId, v.SkillId
FROM (VALUES
    (@Tutorias, @Programacion),
    (@Tutorias, @Educacion),
    (@Reciclaje, @Programacion),
    (@Reciclaje, @Gestion),
    (@Biblioteca, @Programacion),
    (@Biblioteca, @Diseno),
    (@Mentoria, @Educacion),
    (@Mentoria, @Gestion),
    (@Laboratorio, @Investigacion),
    (@Laboratorio, @Educacion),
    (@Recursos, @Programacion),
    (@Recursos, @Gestion)
) AS v (InitiativeId, SkillId)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.InitiativeSkills s
    WHERE s.InitiativeId = v.InitiativeId
      AND s.SkillId = v.SkillId
);

-- 5. Etiquetas

INSERT INTO dbo.InitiativeTags (InitiativeId, Position, Value)
SELECT v.InitiativeId, v.Position, v.Value
FROM (VALUES
    (@Tutorias, 0, N'tutorías'),
    (@Tutorias, 1, N'educación'),
    (@Reciclaje, 0, N'reciclaje'),
    (@Reciclaje, 1, N'sostenibilidad'),
    (@Biblioteca, 0, N'biblioteca'),
    (@Biblioteca, 1, N'recursos'),
    (@Mentoria, 0, N'mentoría'),
    (@Mentoria, 1, N'empleabilidad'),
    (@Laboratorio, 0, N'innovación'),
    (@Laboratorio, 1, N'investigación'),
    (@Recursos, 0, N'gestión'),
    (@Recursos, 1, N'administración')
) AS v (InitiativeId, Position, Value)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.InitiativeTags t
    WHERE t.InitiativeId = v.InitiativeId
      AND (t.Position = v.Position OR t.Value = v.Value)
);

-- 6. Integrantes de las iniciativas

INSERT INTO dbo.InitiativeMembers (
    InitiativeId, UserId, Role, JoinedAt, Position
)
SELECT v.InitiativeId, v.UserId, v.Role, @Now, v.Position
FROM (VALUES
    (@Tutorias, @Laura, N'Propietario', 0),
    (@Reciclaje, @Diego, N'Propietario', 0),
    (@Biblioteca, @Sofia, N'Propietario', 0),
    (@Mentoria, @Andres, N'Propietario', 0),
    (@Laboratorio, @Sofia, N'Propietario', 0),
    (@Recursos, @Andres, N'Propietario', 0),
    (@Biblioteca, @Laura, N'Desarrolladora', 1)
) AS v (InitiativeId, UserId, Role, Position)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.InitiativeMembers m
    WHERE m.InitiativeId = v.InitiativeId
      AND (m.UserId = v.UserId OR m.Position = v.Position)
);

-- 7. Solicitudes de participación

INSERT INTO dbo.Requests (
    InitiativeId, RequesterId, MainSkillId,
    Message, Role, Availability, Status,
    CreatedAt, UpdatedAt, ResolvedAt
)
SELECT
    v.InitiativeId, v.RequesterId, v.MainSkillId,
    v.Message, v.Role, v.Availability, v.Status,
    @Now, @Now,
    CASE
        WHEN v.Status IN (N'Aceptada', N'Rechazada')
        THEN @Now
        ELSE NULL
    END
FROM (VALUES
    (
        @Tutorias, @Diego, @Programacion,
        N'Me interesa contribuir al desarrollo de la plataforma de tutorías.',
        N'Desarrollador', N'15 horas semanales', N'Pendiente'
    ),
    (
        @Biblioteca, @Laura, @Programacion,
        N'Deseo colaborar con el desarrollo de la biblioteca digital.',
        N'Desarrolladora', N'10 horas semanales', N'Aceptada'
    ),
    (
        @Reciclaje, @Andres, @Gestion,
        N'Me gustaría colaborar en la gestión de las campañas de reciclaje.',
        N'Coordinador', N'8 horas semanales', N'Rechazada'
    ),
    (
        @Mentoria, @Sofia, @Educacion,
        N'Deseo participar como mentora en el programa de orientación profesional.',
        N'Mentora', N'5 horas semanales', N'Cancelada'
    )
) AS v (
    InitiativeId, RequesterId, MainSkillId,
    Message, Role, Availability, Status
)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Requests r
    WHERE r.InitiativeId = v.InitiativeId
      AND r.RequesterId = v.RequesterId
);

COMMIT TRANSACTION;
GO
