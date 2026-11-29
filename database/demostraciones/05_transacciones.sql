-- Script 05: demostración de transacciones (requiere 01 a 04).
-- Solo la sección 1 deja datos guardados (una incidencia de demostración).

-- Ids de las cuentas de prueba que usan las demostraciones (válidos durante la sesión).
SELECT set_config('demo.supervisor', (SELECT id_usuario FROM usuario WHERE correo = 'supervisor@prueba.ues.edu.sv')::TEXT, false),
       set_config('demo.docente',    (SELECT id_usuario FROM usuario WHERE correo = 'docente@prueba.ues.edu.sv')::TEXT,    false),
       set_config('demo.admin_mant', (SELECT id_usuario FROM usuario WHERE correo = 'admin.mant@prueba.ues.edu.sv')::TEXT, false);

-- 1. REGISTRO DE UNA INCIDENCIA: todo o nada
-- Igual que POST /api/incidencias: incidencia, historial, aviso, comprobante y foto
-- en una sola transacción. Al hacer COMMIT, tg_min_evidencias exige al menos una foto.
BEGIN;

SELECT fn_registrar_incidencia(
           current_setting('demo.docente')::INTEGER,
           (SELECT id_categoria FROM categoria_dano WHERE nombre = 'Mobiliario'),
           (SELECT ub.id_ubicacion FROM ubicacion ub JOIN edificio e USING (id_edificio)
             WHERE e.codigo = 'AUL' AND ub.nombre = 'Aula 29'),
           'Demostración de transacción: dos sillas del aula tienen las patas sueltas.',
           'Departamento de Ingeniería y Arquitectura') AS id_incidencia_nueva;

SELECT fn_agregar_evidencia(currval(pg_get_serial_sequence('incidencia', 'id_incidencia'))::INTEGER,
           current_setting('demo.docente')::INTEGER,
           'silla.jpg', 'uploads/demo/' || md5(clock_timestamp()::TEXT) || '.jpg', 'image/jpeg', 850000);

COMMIT;

SELECT numero_referencia, estado, total_fotos, fecha_comprobante
FROM v_incidencia ORDER BY id_incidencia DESC LIMIT 1;

-- 2. REGISTRO SIN FOTOGRAFÍA: la transacción se revierte
-- El bloque EXCEPTION actúa como SAVEPOINT y el contador de referencias no avanza.
DO $$
DECLARE
    v_antes   INTEGER := (SELECT ultimo_numero FROM contador_referencia WHERE anio = EXTRACT(YEAR FROM CURRENT_DATE));
    v_despues INTEGER;
BEGIN
    BEGIN
        PERFORM fn_registrar_incidencia(current_setting('demo.docente')::INTEGER, 1, 1,
                    'Reporte que se intenta enviar sin fotografía.', 'Departamento de Ingeniería y Arquitectura');
        SET CONSTRAINTS ALL IMMEDIATE;
        RAISE NOTICE 'No debería llegar aquí.';
    EXCEPTION WHEN SQLSTATE 'P0422' THEN
        RAISE NOTICE 'Rechazado y revertido: %', SQLERRM;
    END;
    v_despues := (SELECT ultimo_numero FROM contador_referencia WHERE anio = EXTRACT(YEAR FROM CURRENT_DATE));
    RAISE NOTICE 'Contador antes: %, después: % (no se perdió ningún número).', v_antes, v_despues;
END;
$$;

-- 3. SAVEPOINT: deshacer solo una parte de la transacción
-- Se deshace la redirección pero se conserva la urgencia; al final, ROLLBACK.
BEGIN;

SELECT set_config('demo.id', (SELECT min(id_incidencia) FROM incidencia
                              WHERE estado = 'recibida' AND unidad_destino IS NULL AND urgencia IS NULL)::TEXT, true);

CALL sp_asignar_urgencia(current_setting('demo.id')::INTEGER, 'media', current_setting('demo.supervisor')::INTEGER);

SAVEPOINT antes_de_redirigir;

CALL sp_redirigir(current_setting('demo.id')::INTEGER, 'Desarrollo Físico', current_setting('demo.supervisor')::INTEGER);
SELECT numero_referencia, urgencia, unidad_mostrada AS unidad_tras_redirigir
FROM v_incidencia WHERE id_incidencia = current_setting('demo.id')::INTEGER;

ROLLBACK TO SAVEPOINT antes_de_redirigir;

SELECT numero_referencia, urgencia, unidad_mostrada AS unidad_tras_rollback_to
FROM v_incidencia WHERE id_incidencia = current_setting('demo.id')::INTEGER;

ROLLBACK;

-- 4. CONCURRENCIA: los procedimientos bloquean la fila con SELECT ... FOR UPDATE
-- Prueba en dos ventanas:
--   A: BEGIN; SELECT * FROM incidencia WHERE id_incidencia = 1 FOR UPDATE;
--   B: CALL sp_asignar_urgencia(1, 'baja', <id supervisor>);  (queda esperando)
--   A: COMMIT;  (B continúa)
-- lock_timeout limita cuánto se espera un bloqueo:
SET lock_timeout = '5s';
RESET lock_timeout;

-- 5. REPEATABLE READ: todas las consultas del reporte ven la misma foto de los datos
BEGIN ISOLATION LEVEL REPEATABLE READ READ ONLY;
SELECT * FROM fn_estadisticas(current_setting('demo.supervisor')::INTEGER, 'categoria', '2026-01-01', '2026-12-31');
SELECT * FROM fn_estadisticas(current_setting('demo.supervisor')::INTEGER, 'edificio',  '2026-01-01', '2026-12-31');
SELECT * FROM fn_estadisticas(current_setting('demo.supervisor')::INTEGER, 'estado',    '2026-01-01', '2026-12-31');
COMMIT;

-- 6. EN EL BACKEND (IncidenciasController.CrearIncidencia, ASP.NET Core + EF Core)
--   await using var tx = await _context.Database.BeginTransactionAsync();
--   SELECT fn_registrar_incidencia(...)   -> una vez
--   SELECT fn_agregar_evidencia(...)      -> por cada foto
--   await tx.CommitAsync();               -> si algo falla, se revierte todo
--                                            y se borran del disco las fotos guardadas
