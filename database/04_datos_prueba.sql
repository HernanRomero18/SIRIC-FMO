-- =====================================================================
-- Script 04: datos de prueba (no usar en producción)
-- Genera 100 incidencias de 2026 con las mismas rutinas que usa la API y las lleva
-- por distintas etapas del ciclo (descartadas, redirigidas, delegadas, en proceso,
-- finalizadas y con conformidad). Las fotografías son rutas ficticias.
-- =====================================================================

DO $$
DECLARE
    v_sup        INTEGER := (SELECT id_usuario FROM usuario WHERE correo = 'supervisor@prueba.ues.edu.sv');
    v_df         INTEGER := (SELECT id_usuario FROM usuario WHERE correo = 'admin.df@prueba.ues.edu.sv');
    v_mant       INTEGER := (SELECT id_usuario FROM usuario WHERE correo = 'admin.mant@prueba.ues.edu.sv');
    v_ordenanza  INTEGER := (SELECT id_usuario FROM usuario WHERE correo = 'ordenanza@prueba.ues.edu.sv');
    v_reportantes INTEGER[] := ARRAY(SELECT id_usuario FROM usuario WHERE rol = 'reportante' ORDER BY id_usuario);
    v_categorias  INTEGER[] := ARRAY(SELECT id_categoria FROM categoria_dano ORDER BY id_categoria);
    v_ubicaciones INTEGER[] := ARRAY(SELECT id_ubicacion FROM ubicacion ORDER BY id_ubicacion);
    v_descripciones TEXT[] := ARRAY[
        'El tomacorriente de la pared del fondo no tiene energía y saca chispas al conectar.',
        'Hay una fuga de agua constante debajo del lavamanos y el piso permanece mojado.',
        'La chapa de la puerta principal no cierra y la puerta queda abierta.',
        'Tres pupitres tienen el respaldo quebrado y no se pueden usar.',
        'Gotera en el techo sobre la fila central; cuando llueve se moja el piso.',
        'Hay una grieta en la pared lateral y el piso está levantado cerca de la entrada.',
        'La pintura de las paredes está muy deteriorada y con manchas de humedad.',
        'El aire acondicionado enciende pero no enfría y gotea sobre los escritorios.',
        'Las ramas de los árboles tapan el canal del techo y se acumulan hojas.',
        'El proyector del aula no tiene soporte y está suelto del cielo falso.'];
    v_externos TEXT[] := ARRAY['Juan Pérez (ordenanza)', 'María López (ordenanza)', 'Carlos Ramírez (ordenanza)'];
    v_formatos formato_imagen[] := ARRAY['image/jpeg', 'image/png', 'image/webp']::formato_imagen[];

    v_id INTEGER; v_ref VARCHAR; v_cat INTEGER; v_fecha TIMESTAMP; v_t TIMESTAMP;
    v_ingreso INTEGER; v_rep INTEGER; v_ext VARCHAR; v_dep VARCHAR;
    v_destino tipo_unidad; v_admin INTEGER; v_prop nivel_urgencia; r DOUBLE PRECISION; n INTEGER;
    v_formato formato_imagen;
BEGIN
    PERFORM setseed(0.2026);

    FOR k IN 1..100 LOOP
        -- Fecha de registro entre enero y noviembre de 2026, de 7:00 a 17:00
        v_fecha := TIMESTAMP '2026-01-08 07:00'
                   + ((k - 1) * 3.13)::INTEGER * INTERVAL '1 day'
                   + floor(random() * 10) * INTERVAL '1 hour'
                   + floor(random() * 60) * INTERVAL '1 minute';

        -- Agua y electricidad son las categorías más frecuentes
        r := random();
        v_cat := CASE WHEN r < 0.20 THEN v_categorias[2]
                      WHEN r < 0.36 THEN v_categorias[1]
                      ELSE v_categorias[3 + floor(random() * 8)::INTEGER] END;

        -- 85 % reportes directos; 15 % registrados por el supervisor
        IF random() < 0.85 THEN
            v_ingreso := v_reportantes[1 + floor(random() * array_length(v_reportantes, 1))::INTEGER];
            v_rep := NULL; v_ext := NULL;
            SELECT departamento INTO v_dep FROM usuario WHERE id_usuario = v_ingreso;
        ELSE
            v_ingreso := v_sup; v_dep := 'Servicios Generales';
            r := random();
            IF r < 0.4 THEN    v_rep := v_ordenanza; v_ext := NULL;
            ELSIF r < 0.8 THEN v_rep := NULL; v_ext := v_externos[1 + floor(random() * 3)::INTEGER];
            ELSE               v_rep := NULL; v_ext := NULL;
            END IF;
        END IF;

        v_id := fn_registrar_incidencia(
                    v_ingreso, v_cat,
                    v_ubicaciones[1 + floor(random() * array_length(v_ubicaciones, 1))::INTEGER],
                    v_descripciones[array_position(v_categorias, v_cat)],
                    v_dep, v_rep, v_ext, v_fecha);
        SELECT numero_referencia INTO v_ref FROM incidencia WHERE id_incidencia = v_id;

        -- De 1 a 3 fotografías
        n := 1 + floor(random() * 3)::INTEGER;
        FOR f IN 1..n LOOP
            v_formato := v_formatos[1 + floor(random() * 3)::INTEGER];
            PERFORM fn_agregar_evidencia(v_id, v_ingreso, 'foto_' || f || '.' || split_part(v_formato::TEXT, '/', 2),
                        'uploads/prueba/' || v_ref || '-' || f || '.' || split_part(v_formato::TEXT, '/', 2),
                        v_formato, 400000 + floor(random() * 3000000)::INTEGER, v_fecha);
        END LOOP;

        -- Las 4 más recientes quedan sin revisar ("Sin redirigir")
        CONTINUE WHEN k > 96;

        -- 3 % el supervisor las descarta como duplicadas antes de redirigir
        IF random() < 0.03 THEN
            CALL sp_cambiar_estado(v_id, 'descartada', v_sup,
                'Reporte duplicado: el mismo daño ya fue reportado esta semana.', NULL, v_fecha + INTERVAL '2 hours');
            CONTINUE;
        END IF;

        -- El supervisor asigna la urgencia (confirma la propuesta o elige una) y redirige
        v_t := v_fecha + INTERVAL '1 hour' + floor(random() * 120) * INTERVAL '1 minute';
        SELECT urgencia_propuesta INTO v_prop FROM incidencia WHERE id_incidencia = v_id;
        CALL sp_asignar_urgencia(v_id,
            COALESCE(v_prop, CASE WHEN random() < 0.5 THEN 'media' WHEN random() < 0.7 THEN 'baja' ELSE 'alta' END::nivel_urgencia),
            v_sup, v_t);

        v_destino := CASE WHEN random() < 0.7 THEN 'Mantenimiento' ELSE 'Desarrollo Físico' END;
        CALL sp_redirigir(v_id, v_destino, v_sup, v_t + INTERVAL '5 minutes');

        -- Desarrollo Físico delega la mitad de las suyas a Mantenimiento
        IF v_destino = 'Desarrollo Físico' AND random() < 0.5 THEN
            CALL sp_redirigir(v_id, 'Mantenimiento', v_df, v_t + INTERVAL '3 hours');
            v_destino := 'Mantenimiento';
        END IF;
        v_admin := CASE WHEN v_destino = 'Mantenimiento' THEN v_mant ELSE v_df END;

        -- Algunas urgencias las reajusta el administrador
        IF v_prop IS NULL AND random() < 0.10 THEN
            CALL sp_asignar_urgencia(v_id, 'alta', v_admin, v_t + INTERVAL '6 hours');
        END IF;

        -- Las de los últimos días quedan en etapas intermedias
        CONTINUE WHEN k > 92;

        -- 3 % la unidad no puede atenderla
        IF random() < 0.03 THEN
            CALL sp_cambiar_estado(v_id, 'descartada', v_admin,
                'No hay materiales disponibles ni presupuesto aprobado para esta reparación.', NULL, v_t + INTERVAL '1 day');
            CONTINUE;
        END IF;

        CALL sp_cambiar_estado(v_id, 'asignada', v_admin, NULL, 'Técnico designado por llamada.', v_t + INTERVAL '1 day');
        CONTINUE WHEN k > 89;
        CALL sp_cambiar_estado(v_id, 'en proceso', v_admin, NULL, NULL, v_t + INTERVAL '2 days');
        CONTINUE WHEN k > 85;

        IF random() < 0.05 THEN
            CALL sp_cambiar_estado(v_id, 'descartada', v_admin,
                'Se suspendió el trabajo: la pieza de repuesto no está disponible en el inventario.', NULL, v_t + INTERVAL '4 days');
            CONTINUE;
        END IF;

        CALL sp_cambiar_estado(v_id, 'finalizada', v_admin,
            'Se realizó la reparación completa y se verificó su funcionamiento en el sitio.', NULL,
            v_t + (3 + floor(random() * 5)) * INTERVAL '1 day');

        CONTINUE WHEN k > 80;

        -- 10 % no conforme: se reabre, se vuelve a finalizar y luego queda conforme
        IF random() < 0.10 THEN
            CALL sp_registrar_conformidad(v_id, FALSE, v_sup, 'El daño persiste después de la reparación.',
                                          v_t + INTERVAL '9 days');
            CALL sp_cambiar_estado(v_id, 'finalizada', v_admin,
                'Se repitió la reparación y se cambió la pieza dañada; funciona correctamente.', NULL,
                v_t + INTERVAL '11 days');
        END IF;
        CALL sp_registrar_conformidad(v_id, TRUE, v_sup, NULL, v_t + INTERVAL '12 days');
    END LOOP;

    -- Las notificaciones de más de un mes se marcan como leídas
    UPDATE notificacion SET leida = TRUE
     WHERE fecha_creacion < (SELECT max(fecha_registro) FROM incidencia) - INTERVAL '30 days';
END;
$$;

-- Actualiza las estadísticas del planificador después de la carga
ANALYZE;

-- Resumen de lo generado
SELECT estado, count(*) AS incidencias FROM incidencia GROUP BY estado ORDER BY estado;
SELECT unidad_mostrada AS unidad, count(*) AS incidencias FROM v_incidencia GROUP BY 1 ORDER BY 1;
