-- =====================================================================
-- Script 03: semilla (catálogos y cuentas iniciales)
-- Los edificios y espacios son provisionales: reemplácenlos por la lista real.
-- =====================================================================

BEGIN;

-- Categorías de daño. Agua y electricidad proponen urgencia alta.
INSERT INTO categoria_dano (nombre, descripcion, urgencia_sugerida) VALUES
 ('Electricidad',          'Tomacorrientes, luminarias, interruptores, cableado, tableros.', 'alta'),
 ('Agua y fontanería',     'Tuberías, fugas, inodoros, lavamanos, bombeo, cisternas.',      'alta'),
 ('Puertas y ventanas',    'Chapas, bisagras, vidrios, marcos, persianas.',                  NULL),
 ('Mobiliario',            'Pupitres, sillas, mesas, escritorios, pizarras.',                NULL),
 ('Techos y estructura',   'Goteras, láminas, canales, cielo falso, columnas.',              NULL),
 ('Pisos y paredes',       'Pisos dañados, grietas, humedad en paredes.',                    NULL),
 ('Pintura',               'Paredes, puertas o estructuras que necesitan pintura.',          NULL),
 ('Aire acondicionado',    'Equipos que no enfrían, gotean o no encienden.',                 NULL),
 ('Jardinería y limpieza', 'Poda, chapoda, limpieza de canales y áreas verdes.',            NULL),
 ('Otros',                 'Daños que no encajan en las categorías anteriores.',             NULL);

-- Edificios del campus.
INSERT INTO edificio (codigo, nombre, descripcion) VALUES
 ('AUL', 'Edificio de Aulas',                         'Aulas de uso común de la Facultad.'),
 ('ING', 'Departamento de Ingeniería y Arquitectura', 'Aulas, laboratorios y oficinas del departamento.'),
 ('MED', 'Departamento de Medicina',                  'Incluye el edificio común de Medicina.'),
 ('ECO', 'Departamento de Ciencias Económicas',       'Aulas de Economía.'),
 ('BIO', 'Departamento de Biología',                  NULL),
 ('AGR', 'Departamento de Agronomía',                 NULL),
 ('BIB', 'Biblioteca',                                NULL),
 ('ADM', 'Edificio Administrativo',                   'Decanato y unidades administrativas.'),
 ('EXT', 'Áreas exteriores',                          'Pasillos, parqueos, zonas verdes, pozo y cisterna.');

-- Espacios de cada edificio.
INSERT INTO ubicacion (id_edificio, nombre, nivel)
SELECT e.id_edificio, x.nombre, x.nivel
FROM (VALUES
 ('AUL', 'Aula 27', 'Segundo nivel'), ('AUL', 'Aula 28', 'Segundo nivel'), ('AUL', 'Aula 29', 'Segundo nivel'),
 ('AUL', 'Sanitarios', 'Planta baja'),
 ('ING', 'Aula 101', 'Planta baja'), ('ING', 'Aula 102', 'Planta baja'), ('ING', 'Aula 201', 'Segundo nivel'),
 ('ING', 'Laboratorio de Cómputo 1', 'Planta baja'), ('ING', 'Laboratorio de Redes', 'Segundo nivel'),
 ('ING', 'Sanitarios', 'Planta baja'), ('ING', 'Sala de docentes', 'Segundo nivel'),
 ('MED', 'Aula 1', 'Planta baja'), ('MED', 'Aula 2', 'Planta baja'), ('MED', 'Laboratorio de Anatomía', 'Planta baja'),
 ('MED', 'Sanitarios del edificio común', 'Planta baja'),
 ('ECO', 'Aula E-1', 'Planta baja'), ('ECO', 'Aula E-2', 'Planta baja'), ('ECO', 'Aula E-3', 'Segundo nivel'),
 ('ECO', 'Sanitarios', 'Planta baja'),
 ('BIO', 'Laboratorio de Biología', 'Planta baja'), ('BIO', 'Aula B-1', 'Planta baja'),
 ('AGR', 'Aula A-1', 'Planta baja'), ('AGR', 'Invernadero', NULL),
 ('BIB', 'Sala de lectura', 'Planta baja'), ('BIB', 'Sanitarios', 'Planta baja'),
 ('ADM', 'Decanato', 'Segundo nivel'), ('ADM', 'Servicios Generales', 'Planta baja'), ('ADM', 'Pasillo principal', 'Planta baja'),
 ('EXT', 'Parqueo principal', NULL), ('EXT', 'Pozo y cisterna', NULL), ('EXT', 'Zonas verdes', NULL),
 ('EXT', 'Pasillos exteriores', NULL)
) AS x(codigo, nombre, nivel)
JOIN edificio e ON e.codigo = x.codigo;

-- Una cuenta de prueba por rol y unidad; todas con la contraseña Incidencias2026
-- (hash bcrypt generado con pgcrypto). Cámbienlas antes de usar datos reales.
INSERT INTO usuario (nombre, apellido, correo, contrasena_hash, departamento, rol, tipo_comunidad, unidad)
SELECT x.nombre, x.apellido, x.correo, crypt('Incidencias2026', gen_salt('bf', 10)), x.departamento,
       x.rol::tipo_rol, x.tipo::tipo_comunidad, x.unidad::tipo_unidad
FROM (VALUES
 ('Admin',      'Desarrollo Físico',   'admin.df@prueba.ues.edu.sv',       'Unidad de Desarrollo Físico',               'administrador', NULL,                      'Desarrollo Físico'),
 ('Admin',      'Mantenimiento',       'admin.mant@prueba.ues.edu.sv',     'Unidad de Mantenimiento',                   'administrador', NULL,                      'Mantenimiento'),
 ('Supervisor', 'Servicios Generales', 'supervisor@prueba.ues.edu.sv',     'Servicios Generales',                       'supervisor',    NULL,                      NULL),
 ('Docente',    'Prueba',              'docente@prueba.ues.edu.sv',        'Departamento de Ingeniería y Arquitectura', 'reportante',    'docente',                 NULL),
 ('Estudiante', 'Prueba',              'estudiante@prueba.ues.edu.sv',     'Ingeniería de Sistemas Informáticos',       'reportante',    'estudiante',              NULL),
 ('Ordenanza',  'Prueba',              'ordenanza@prueba.ues.edu.sv',      'Servicios Generales',                       'reportante',    'ordenanza',               NULL),
 ('Personal',   'Administrativo',      'administrativo@prueba.ues.edu.sv', 'Administración Académica',                  'reportante',    'personal administrativo', NULL)
) AS x(nombre, apellido, correo, departamento, rol, tipo, unidad);

COMMIT;

-- Verificación rápida
SELECT rol, unidad, count(*) AS cuentas FROM usuario GROUP BY rol, unidad ORDER BY rol, unidad;
