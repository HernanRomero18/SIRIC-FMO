-- Script 06: optimización de consultas e índices con EXPLAIN (requiere 01 a 04).
-- La sección 2 carga 50 000 incidencias dentro de una transacción que termina en
-- ROLLBACK. No la ejecuten mientras el sistema está en uso (bloquea la tabla).

-- 0. ÍNDICES QUE EXISTEN EN LA BASE
SELECT tablename AS tabla, indexname AS indice, indexdef AS definicion
FROM pg_indexes
WHERE schemaname = 'public'
ORDER BY tablename, indexname;

-- 1. CON LOS 100 DATOS DE PRUEBA
-- Con pocas filas PostgreSQL prefiere Seq Scan porque es más barato; lo que importa
-- es el tiempo total del panel (RNF-01 pide 3 segundos o menos).
EXPLAIN (ANALYZE, BUFFERS)
SELECT * FROM fn_panel((SELECT id_usuario FROM usuario WHERE correo = 'supervisor@prueba.ues.edu.sv'));

-- ---------------------------------------------------------------------
-- 2. CON 50 000 INCIDENCIAS
-- ---------------------------------------------------------------------
BEGIN;

-- Se apagan los triggers propios para cargar rápido; el ROLLBACK final los reactiva.
ALTER TABLE incidencia DISABLE TRIGGER USER;

INSERT INTO incidencia (numero_referencia, id_usuario_reportante, id_usuario_ingreso, departamento,
                        id_categoria, id_ubicacion, estado, urgencia_propuesta, urgencia, unidad_destino,
                        descripcion, fecha_registro, criterio_cierre, fecha_cierre)
SELECT 'INC-2025-' || lpad(g::TEXT, 6, '0'),
       rep.id, rep.id, 'Departamento de prueba',
       cat.id_categoria, ub.id_ubicacion,
       est.estado, cat.urgencia_sugerida,
       CASE WHEN est.estado = 'recibida' AND g % 3 = 0 THEN NULL
            ELSE (ARRAY['baja', 'media', 'alta']::nivel_urgencia[])[1 + g % 3] END,
       CASE WHEN est.estado = 'recibida' AND g % 3 = 0 THEN NULL
            WHEN g % 10 < 7 THEN 'Mantenimiento'::tipo_unidad ELSE 'Desarrollo Físico' END,
       'Incidencia generada para medir el rendimiento de las consultas.',
       fec.f,
       CASE WHEN est.estado IN ('finalizada', 'descartada') THEN 'Cierre generado para la prueba de volumen.' END,
       CASE WHEN est.estado IN ('finalizada', 'descartada') THEN fec.f + INTERVAL '3 days' END
FROM generate_series(1, 50000) AS g
CROSS JOIN LATERAL (SELECT TIMESTAMP '2025-01-01 07:00' + g * INTERVAL '10 minutes' AS f) fec
CROSS JOIN LATERAL (SELECT (ARRAY['recibida', 'asignada', 'en proceso', 'finalizada', 'finalizada',
                                  'finalizada', 'finalizada', 'finalizada', 'descartada', 'finalizada']
                            ::estado_incidencia[])[1 + g % 10] AS estado) est
CROSS JOIN LATERAL (SELECT id_categoria, urgencia_sugerida FROM categoria_dano
                    ORDER BY id_categoria OFFSET g % 10 LIMIT 1) cat
CROSS JOIN LATERAL (SELECT id_ubicacion FROM ubicacion
                    ORDER BY id_ubicacion OFFSET g % 32 LIMIT 1) ub
CROSS JOIN LATERAL (SELECT id_usuario AS id FROM usuario WHERE rol = 'reportante'
                    ORDER BY id_usuario OFFSET g % 4 LIMIT 1) rep;

ANALYZE incidencia;
SELECT count(*) AS incidencias_para_medir FROM incidencia;

-- 2.1 Panel de Mantenimiento: Index Scan sobre ix_incidencia_panel_orden, sin ordenar toda la tabla.
EXPLAIN (ANALYZE, BUFFERS)
SELECT v.* FROM v_incidencia v
WHERE v.unidad_destino = ANY (ARRAY['Mantenimiento']::tipo_unidad[])
ORDER BY v.urgencia_efectiva DESC NULLS LAST, v.fecha_registro ASC
LIMIT 50;

-- 2.2 Bandeja "Sin redirigir": usa el índice parcial ix_incidencia_sin_redirigir.
EXPLAIN (ANALYZE, BUFFERS)
SELECT numero_referencia, fecha_registro FROM incidencia
WHERE unidad_destino IS NULL AND estado = 'recibida'
ORDER BY fecha_registro;

-- 2.3 Rango de fechas con la columna sola a la izquierda: usa ix_incidencia_fecha.
EXPLAIN (ANALYZE, BUFFERS)
SELECT count(*) FROM incidencia
WHERE fecha_registro >= DATE '2025-03-01' AND fecha_registro < DATE '2025-03-31' + 1;

-- 2.4 La misma consulta con fecha_registro::DATE: el índice no sirve (Seq Scan). Compárenla con 2.3.
EXPLAIN (ANALYZE, BUFFERS)
SELECT count(*) FROM incidencia
WHERE fecha_registro::DATE BETWEEN DATE '2025-03-01' AND DATE '2025-03-31';

-- 2.5 Un tipo de daño en un rango: el planificador elige el índice más barato.
EXPLAIN (ANALYZE, BUFFERS)
SELECT id_categoria, count(*) FROM incidencia
WHERE id_categoria = 1 AND fecha_registro >= DATE '2025-06-01' AND fecha_registro < DATE '2025-07-01'
GROUP BY id_categoria;

-- 2.6 Llamar a fn_puede_ver fila por fila contra una condición directa sobre unidad_destino.
EXPLAIN (ANALYZE)
SELECT count(*) FROM incidencia i
WHERE fn_puede_ver((SELECT id_usuario FROM usuario WHERE correo = 'admin.mant@prueba.ues.edu.sv'), i.id_incidencia);

EXPLAIN (ANALYZE)
SELECT count(*) FROM incidencia i
WHERE i.unidad_destino = ANY (ARRAY['Mantenimiento']::tipo_unidad[]);

-- 2.7 Sin los índices de fecha, la consulta 2.3 vuelve a Seq Scan.
DROP INDEX ix_incidencia_fecha;
DROP INDEX ix_incidencia_categoria;
EXPLAIN (ANALYZE, BUFFERS)
SELECT count(*) FROM incidencia
WHERE fecha_registro >= DATE '2025-03-01' AND fecha_registro < DATE '2025-03-31' + 1;

ROLLBACK;

-- Comprobación: todo volvió a su estado original
SELECT count(*) AS incidencias FROM incidencia;
SELECT count(*) AS indices_de_incidencia FROM pg_indexes WHERE tablename = 'incidencia';
SELECT tgname AS trigger, tgenabled = 'O' AS activo FROM pg_trigger
WHERE tgrelid = 'incidencia'::regclass AND NOT tgisinternal ORDER BY tgname;

-- 3. USO REAL DE LOS ÍNDICES (idx_scan = 0 por mucho tiempo: candidato a eliminarse)
SELECT relname AS tabla, indexrelname AS indice, idx_scan AS veces_usado,
       pg_size_pretty(pg_relation_size(indexrelid)) AS tamano
FROM pg_stat_user_indexes
ORDER BY relname, indexrelname;
