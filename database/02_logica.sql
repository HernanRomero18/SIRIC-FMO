-- =====================================================================
-- Script 02: lógica (funciones, procedimientos almacenados, triggers y vistas)
-- Se puede volver a ejecutar para actualizar la lógica sin borrar los datos.
-- Errores propios (SQLSTATE) que la API traduce a HTTP:
--   P0401 -> 401, P0403 -> 403, P0404 -> 404, P0409 -> 409, P0422 -> 422
-- =====================================================================

-- ---------------------------------------------------------------------
-- 1. FUNCIONES DE APOYO
-- ---------------------------------------------------------------------

-- Devuelve la cuenta si existe y está activa; si no, lanza P0401.
CREATE OR REPLACE FUNCTION fn_usuario_activo(p_id_usuario INTEGER)
RETURNS usuario LANGUAGE plpgsql STABLE AS $$
DECLARE u usuario;
BEGIN
    SELECT * INTO u FROM usuario WHERE id_usuario = p_id_usuario AND activo;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Usuario no válido o desactivado.' USING ERRCODE = 'P0401';
    END IF;
    RETURN u;
END;
$$;

-- Unidades cuyas incidencias puede ver un usuario (NULL = todas, para el supervisor).
-- El reportante no tiene acceso al panel.
CREATE OR REPLACE FUNCTION fn_unidades_visibles(p_id_usuario INTEGER, p_funcion VARCHAR)
RETURNS tipo_unidad[] LANGUAGE plpgsql STABLE AS $$
DECLARE u usuario := fn_usuario_activo(p_id_usuario);
BEGIN
    IF u.rol = 'supervisor' THEN
        RETURN NULL;
    ELSIF u.rol = 'administrador' AND u.unidad = 'Desarrollo Físico' THEN
        RETURN ARRAY['Desarrollo Físico', 'Mantenimiento']::tipo_unidad[];
    ELSIF u.rol = 'administrador' THEN
        RETURN ARRAY[u.unidad];
    END IF;
    RAISE EXCEPTION 'Su rol no tiene acceso %.', p_funcion USING ERRCODE = 'P0403';
END;
$$;

-- Indica si el usuario puede ver la incidencia según su rol y unidad.
CREATE OR REPLACE FUNCTION fn_puede_ver(p_id_usuario INTEGER, p_id_incidencia INTEGER)
RETURNS BOOLEAN LANGUAGE plpgsql STABLE AS $$
DECLARE
    u usuario;
    i incidencia;
BEGIN
    SELECT * INTO u FROM usuario WHERE id_usuario = p_id_usuario AND activo;
    SELECT * INTO i FROM incidencia WHERE id_incidencia = p_id_incidencia;
    IF u.id_usuario IS NULL OR i.id_incidencia IS NULL THEN
        RETURN FALSE;
    END IF;
    RETURN CASE
        WHEN u.rol = 'supervisor' THEN TRUE
        WHEN u.rol = 'administrador' AND u.unidad = 'Desarrollo Físico'
             THEN i.unidad_destino IS NOT NULL
        WHEN u.rol = 'administrador' THEN i.unidad_destino IS NOT DISTINCT FROM u.unidad
        ELSE i.id_usuario_reportante IS NOT DISTINCT FROM u.id_usuario
             OR i.id_usuario_ingreso = u.id_usuario
    END;
END;
$$;

-- Siguiente número INC-AAAA-NNNNNN. El consecutivo reinicia cada año y la fila del
-- año queda bloqueada hasta el fin de la transacción, así no se repiten números.
CREATE OR REPLACE FUNCTION fn_siguiente_referencia(p_anio INTEGER)
RETURNS VARCHAR LANGUAGE plpgsql AS $$
DECLARE v_num INTEGER;
BEGIN
    INSERT INTO contador_referencia (anio, ultimo_numero)
    VALUES (p_anio, 1)
    ON CONFLICT (anio) DO UPDATE
        SET ultimo_numero = contador_referencia.ultimo_numero + 1
    RETURNING ultimo_numero INTO v_num;
    RETURN 'INC-' || p_anio::TEXT || '-' || lpad(v_num::TEXT, 6, '0');
END;
$$;

-- Crea un aviso para cada supervisor activo, salvo para quien hizo la acción.
CREATE OR REPLACE FUNCTION fn_notificar_supervisores(
    p_id_incidencia INTEGER, p_tipo tipo_notificacion, p_mensaje VARCHAR,
    p_excluir INTEGER DEFAULT NULL, p_fecha TIMESTAMP DEFAULT NULL)
RETURNS VOID LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO notificacion (id_usuario, id_incidencia, tipo, mensaje, fecha_creacion)
    SELECT u.id_usuario, p_id_incidencia, p_tipo, left(p_mensaje, 255), COALESCE(p_fecha, CURRENT_TIMESTAMP)
    FROM usuario u
    WHERE u.rol = 'supervisor' AND u.activo
      AND u.id_usuario IS DISTINCT FROM p_excluir;

    PERFORM pg_notify('notificaciones',
        json_build_object('id_incidencia', p_id_incidencia, 'tipo', p_tipo)::TEXT);
END;
$$;

-- ---------------------------------------------------------------------
-- 2. TRIGGERS DE INTEGRIDAD
-- ---------------------------------------------------------------------

-- Guarda el correo en minúsculas y sin espacios, y recorta nombre, apellido y departamento.
CREATE OR REPLACE FUNCTION fn_tg_usuario_normalizar()
RETURNS TRIGGER LANGUAGE plpgsql AS $$
BEGIN
    NEW.correo       := lower(btrim(NEW.correo));
    NEW.nombre       := btrim(NEW.nombre);
    NEW.apellido     := btrim(NEW.apellido);
    NEW.departamento := btrim(NEW.departamento);
    RETURN NEW;
END;
$$;
CREATE OR REPLACE TRIGGER tg_usuario_normalizar
    BEFORE INSERT OR UPDATE OF correo, nombre, apellido, departamento ON usuario
    FOR EACH ROW EXECUTE FUNCTION fn_tg_usuario_normalizar();

-- Impide borrar registros: las cuentas se desactivan y las incidencias se descartan.
CREATE OR REPLACE FUNCTION fn_tg_bloquear_eliminacion()
RETURNS TRIGGER LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'No se permite eliminar registros de la tabla %. Use la desactivación o el estado descartada.',
        TG_TABLE_NAME USING ERRCODE = 'P0403';
END;
$$;
CREATE OR REPLACE TRIGGER tg_no_borrar_usuario     BEFORE DELETE ON usuario            FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_eliminacion();
CREATE OR REPLACE TRIGGER tg_no_borrar_incidencia  BEFORE DELETE ON incidencia         FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_eliminacion();
CREATE OR REPLACE TRIGGER tg_no_borrar_evidencia   BEFORE DELETE ON evidencia          FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_eliminacion();
CREATE OR REPLACE TRIGGER tg_no_borrar_comprobante BEFORE DELETE ON comprobante        FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_eliminacion();
CREATE OR REPLACE TRIGGER tg_no_borrar_hestado     BEFORE DELETE ON historial_estado   FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_eliminacion();
CREATE OR REPLACE TRIGGER tg_no_borrar_hurgencia   BEFORE DELETE ON historial_urgencia FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_eliminacion();
CREATE OR REPLACE TRIGGER tg_no_borrar_redireccion BEFORE DELETE ON redireccion        FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_eliminacion();
CREATE OR REPLACE TRIGGER tg_no_borrar_conformidad BEFORE DELETE ON conformidad        FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_eliminacion();

-- Impide modificar las bitácoras, la evidencia y el comprobante.
CREATE OR REPLACE FUNCTION fn_tg_bloquear_modificacion()
RETURNS TRIGGER LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'Los registros de la tabla % no se pueden modificar.', TG_TABLE_NAME USING ERRCODE = 'P0403';
END;
$$;
CREATE OR REPLACE TRIGGER tg_inmutable_hestado     BEFORE UPDATE ON historial_estado   FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_modificacion();
CREATE OR REPLACE TRIGGER tg_inmutable_hurgencia   BEFORE UPDATE ON historial_urgencia FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_modificacion();
CREATE OR REPLACE TRIGGER tg_inmutable_redireccion BEFORE UPDATE ON redireccion        FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_modificacion();
CREATE OR REPLACE TRIGGER tg_inmutable_conformidad BEFORE UPDATE ON conformidad        FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_modificacion();
CREATE OR REPLACE TRIGGER tg_inmutable_comprobante BEFORE UPDATE ON comprobante        FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_modificacion();
CREATE OR REPLACE TRIGGER tg_inmutable_evidencia   BEFORE UPDATE ON evidencia          FOR EACH ROW EXECUTE FUNCTION fn_tg_bloquear_modificacion();

-- Impide cambiar el número, la fecha y el origen de una incidencia ya registrada.
CREATE OR REPLACE FUNCTION fn_tg_incidencia_origen_fijo()
RETURNS TRIGGER LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.numero_referencia         IS DISTINCT FROM OLD.numero_referencia
    OR NEW.fecha_registro            IS DISTINCT FROM OLD.fecha_registro
    OR NEW.id_usuario_ingreso        IS DISTINCT FROM OLD.id_usuario_ingreso
    OR NEW.id_usuario_reportante     IS DISTINCT FROM OLD.id_usuario_reportante
    OR NEW.nombre_reportante_externo IS DISTINCT FROM OLD.nombre_reportante_externo
    OR NEW.urgencia_propuesta        IS DISTINCT FROM OLD.urgencia_propuesta THEN
        RAISE EXCEPTION 'El número, la fecha de registro, el origen y la urgencia propuesta de una incidencia no se modifican.'
            USING ERRCODE = 'P0403';
    END IF;
    RETURN NEW;
END;
$$;
CREATE OR REPLACE TRIGGER tg_incidencia_origen_fijo
    BEFORE UPDATE ON incidencia
    FOR EACH ROW EXECUTE FUNCTION fn_tg_incidencia_origen_fijo();

-- Toda incidencia nace "recibida" y solo admite las transiciones de estado permitidas.
CREATE OR REPLACE FUNCTION fn_tg_incidencia_estado()
RETURNS TRIGGER LANGUAGE plpgsql AS $$
BEGIN
    IF TG_OP = 'INSERT' AND NEW.estado <> 'recibida' THEN
        RAISE EXCEPTION 'Toda incidencia inicia en estado recibida.' USING ERRCODE = 'P0409';
    END IF;
    IF TG_OP = 'UPDATE' AND NEW.estado <> OLD.estado AND NOT (
           (OLD.estado = 'recibida'   AND NEW.estado IN ('asignada', 'descartada'))
        OR (OLD.estado = 'asignada'   AND NEW.estado IN ('en proceso', 'descartada'))
        OR (OLD.estado = 'en proceso' AND NEW.estado IN ('finalizada', 'descartada'))
        OR (OLD.estado IN ('finalizada', 'descartada') AND NEW.estado = 'en proceso')
    ) THEN
        RAISE EXCEPTION 'Transición no permitida: de "%" a "%".', OLD.estado, NEW.estado USING ERRCODE = 'P0409';
    END IF;
    RETURN NEW;
END;
$$;
CREATE OR REPLACE TRIGGER tg_incidencia_estado
    BEFORE INSERT OR UPDATE OF estado ON incidencia
    FOR EACH ROW EXECUTE FUNCTION fn_tg_incidencia_estado();

-- Máximo 5 fotografías por incidencia.
CREATE OR REPLACE FUNCTION fn_tg_max_evidencias()
RETURNS TRIGGER LANGUAGE plpgsql AS $$
BEGIN
    PERFORM 1 FROM incidencia WHERE id_incidencia = NEW.id_incidencia FOR UPDATE;
    IF (SELECT count(*) FROM evidencia WHERE id_incidencia = NEW.id_incidencia) >= 5 THEN
        RAISE EXCEPTION 'Una incidencia admite como máximo 5 fotografías.' USING ERRCODE = 'P0422';
    END IF;
    RETURN NEW;
END;
$$;
CREATE OR REPLACE TRIGGER tg_max_evidencias
    BEFORE INSERT ON evidencia
    FOR EACH ROW EXECUTE FUNCTION fn_tg_max_evidencias();

-- Trigger diferido: al hacer COMMIT, toda incidencia debe tener al menos una fotografía.
CREATE OR REPLACE FUNCTION fn_tg_min_evidencias()
RETURNS TRIGGER LANGUAGE plpgsql AS $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM evidencia WHERE id_incidencia = NEW.id_incidencia) THEN
        RAISE EXCEPTION 'Falta el campo obligatorio: fotografía. La incidencia % debe tener al menos una.',
            NEW.numero_referencia USING ERRCODE = 'P0422';
    END IF;
    RETURN NULL;
END;
$$;
DROP TRIGGER IF EXISTS tg_min_evidencias ON incidencia;
CREATE CONSTRAINT TRIGGER tg_min_evidencias
    AFTER INSERT ON incidencia
    DEFERRABLE INITIALLY DEFERRED
    FOR EACH ROW EXECUTE FUNCTION fn_tg_min_evidencias();

-- ---------------------------------------------------------------------
-- 3. CUENTAS Y SESIONES
-- ---------------------------------------------------------------------

-- Registro público de una cuenta de reportante. Devuelve el id.
CREATE OR REPLACE FUNCTION fn_registrar_reportante(
    p_nombre          VARCHAR,
    p_apellido        VARCHAR,
    p_correo          VARCHAR,
    p_contrasena_hash VARCHAR,
    p_departamento    VARCHAR,
    p_tipo_comunidad  tipo_comunidad)
RETURNS INTEGER LANGUAGE plpgsql AS $$
DECLARE v_id INTEGER;
BEGIN
    IF p_tipo_comunidad IS NULL THEN
        RAISE EXCEPTION 'Falta el campo obligatorio: tipo de comunidad.' USING ERRCODE = 'P0422';
    END IF;
    IF EXISTS (SELECT 1 FROM usuario WHERE correo = lower(btrim(p_correo))) THEN
        RAISE EXCEPTION 'El correo % ya está registrado.', p_correo USING ERRCODE = '23505';
    END IF;
    INSERT INTO usuario (nombre, apellido, correo, contrasena_hash, departamento, rol, tipo_comunidad)
    VALUES (p_nombre, p_apellido, p_correo, p_contrasena_hash, p_departamento, 'reportante', p_tipo_comunidad)
    RETURNING id_usuario INTO v_id;
    RETURN v_id;
END;
$$;

-- Verifica que el usuario sea el administrador de Desarrollo Físico.
CREATE OR REPLACE FUNCTION fn_validar_gestor_cuentas(p_id_admin INTEGER)
RETURNS VOID LANGUAGE plpgsql STABLE AS $$
DECLARE u usuario := fn_usuario_activo(p_id_admin);
BEGIN
    IF NOT (u.rol = 'administrador' AND u.unidad = 'Desarrollo Físico') THEN
        RAISE EXCEPTION 'Solo el administrador de Desarrollo Físico gestiona cuentas.' USING ERRCODE = 'P0403';
    END IF;
END;
$$;

-- Crea una cuenta de cualquier rol. Devuelve el id.
CREATE OR REPLACE FUNCTION fn_crear_cuenta(
    p_id_admin        INTEGER,
    p_nombre          VARCHAR,
    p_apellido        VARCHAR,
    p_correo          VARCHAR,
    p_contrasena_hash VARCHAR,
    p_departamento    VARCHAR,
    p_rol             tipo_rol,
    p_tipo_comunidad  tipo_comunidad DEFAULT NULL,
    p_unidad          tipo_unidad    DEFAULT NULL)
RETURNS INTEGER LANGUAGE plpgsql AS $$
DECLARE v_id INTEGER;
BEGIN
    PERFORM fn_validar_gestor_cuentas(p_id_admin);
    IF EXISTS (SELECT 1 FROM usuario WHERE correo = lower(btrim(p_correo))) THEN
        RAISE EXCEPTION 'El correo % ya está registrado.', p_correo USING ERRCODE = '23505';
    END IF;
    INSERT INTO usuario (nombre, apellido, correo, contrasena_hash, departamento, rol, tipo_comunidad, unidad)
    VALUES (p_nombre, p_apellido, p_correo, p_contrasena_hash, p_departamento, p_rol, p_tipo_comunidad, p_unidad)
    RETURNING id_usuario INTO v_id;
    RETURN v_id;
END;
$$;

-- Modifica los datos de una cuenta (no la contraseña ni el estado activo).
CREATE OR REPLACE PROCEDURE sp_modificar_cuenta(
    p_id_admin        INTEGER,
    p_id_usuario      INTEGER,
    p_nombre          VARCHAR,
    p_apellido        VARCHAR,
    p_correo          VARCHAR,
    p_departamento    VARCHAR,
    p_rol             tipo_rol,
    p_tipo_comunidad  tipo_comunidad DEFAULT NULL,
    p_unidad          tipo_unidad    DEFAULT NULL)
LANGUAGE plpgsql AS $$
BEGIN
    PERFORM fn_validar_gestor_cuentas(p_id_admin);
    IF p_id_usuario = p_id_admin AND (p_rol <> 'administrador' OR p_unidad IS DISTINCT FROM 'Desarrollo Físico') THEN
        RAISE EXCEPTION 'No puede quitarse a sí mismo el rol de administrador de Desarrollo Físico.' USING ERRCODE = 'P0409';
    END IF;
    IF EXISTS (SELECT 1 FROM usuario WHERE correo = lower(btrim(p_correo)) AND id_usuario <> p_id_usuario) THEN
        RAISE EXCEPTION 'El correo % ya está registrado.', p_correo USING ERRCODE = '23505';
    END IF;
    UPDATE usuario
       SET nombre = p_nombre, apellido = p_apellido, correo = p_correo, departamento = p_departamento,
           rol = p_rol, tipo_comunidad = p_tipo_comunidad, unidad = p_unidad
     WHERE id_usuario = p_id_usuario;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La cuenta % no existe.', p_id_usuario USING ERRCODE = 'P0404';
    END IF;
END;
$$;

-- Desactiva o reactiva una cuenta; al desactivarla se cierran sus sesiones.
CREATE OR REPLACE PROCEDURE sp_cambiar_estado_cuenta(p_id_admin INTEGER, p_id_usuario INTEGER, p_activo BOOLEAN)
LANGUAGE plpgsql AS $$
BEGIN
    PERFORM fn_validar_gestor_cuentas(p_id_admin);
    IF p_id_usuario = p_id_admin AND NOT p_activo THEN
        RAISE EXCEPTION 'No puede desactivar su propia cuenta.' USING ERRCODE = 'P0409';
    END IF;
    UPDATE usuario SET activo = p_activo WHERE id_usuario = p_id_usuario;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La cuenta % no existe.', p_id_usuario USING ERRCODE = 'P0404';
    END IF;
    IF NOT p_activo THEN
        UPDATE sesion SET activa = FALSE WHERE id_usuario = p_id_usuario AND activa;
    END IF;
END;
$$;

-- Cambia la contraseña (propia, o de otra cuenta si es el administrador de
-- Desarrollo Físico) y cierra las sesiones abiertas de esa cuenta.
CREATE OR REPLACE PROCEDURE sp_cambiar_contrasena(p_id_actor INTEGER, p_id_usuario INTEGER, p_contrasena_hash VARCHAR)
LANGUAGE plpgsql AS $$
BEGIN
    IF p_id_actor <> p_id_usuario THEN
        PERFORM fn_validar_gestor_cuentas(p_id_actor);
    ELSE
        PERFORM fn_usuario_activo(p_id_actor);
    END IF;
    UPDATE usuario SET contrasena_hash = p_contrasena_hash WHERE id_usuario = p_id_usuario;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La cuenta % no existe.', p_id_usuario USING ERRCODE = 'P0404';
    END IF;
    UPDATE sesion SET activa = FALSE WHERE id_usuario = p_id_usuario AND activa;
END;
$$;

-- Datos de acceso de una cuenta activa (consulta de apoyo; la API no la usa).
CREATE OR REPLACE FUNCTION fn_datos_acceso(p_correo VARCHAR)
RETURNS TABLE (id_usuario INTEGER, contrasena_hash VARCHAR, rol tipo_rol, unidad tipo_unidad)
LANGUAGE sql STABLE AS $$
    SELECT u.id_usuario, u.contrasena_hash, u.rol, u.unidad
    FROM usuario u
    WHERE u.correo = lower(btrim(p_correo)) AND u.activo;
$$;

-- Abre una sesión con el hash del token. Devuelve su id.
CREATE OR REPLACE FUNCTION fn_iniciar_sesion(p_id_usuario INTEGER, p_token_hash VARCHAR)
RETURNS BIGINT LANGUAGE plpgsql AS $$
DECLARE v_id BIGINT;
BEGIN
    PERFORM fn_usuario_activo(p_id_usuario);
    INSERT INTO sesion (id_usuario, token_hash) VALUES (p_id_usuario, p_token_hash)
    RETURNING id_sesion INTO v_id;
    RETURN v_id;
END;
$$;

-- Valida la sesión y renueva ultima_actividad. Si pasaron más de 30 minutos
-- sin actividad, la cierra y no devuelve filas.
CREATE OR REPLACE FUNCTION fn_validar_sesion(p_token_hash VARCHAR)
RETURNS TABLE (id_usuario INTEGER, nombre_completo TEXT, rol tipo_rol, unidad tipo_unidad)
LANGUAGE plpgsql AS $$
DECLARE s sesion;
BEGIN
    SELECT * INTO s FROM sesion WHERE token_hash = p_token_hash AND activa FOR UPDATE;
    IF NOT FOUND THEN
        RETURN;
    END IF;
    IF s.ultima_actividad < CURRENT_TIMESTAMP - INTERVAL '30 minutes' THEN
        UPDATE sesion SET activa = FALSE WHERE id_sesion = s.id_sesion;
        RETURN;
    END IF;
    UPDATE sesion SET ultima_actividad = CURRENT_TIMESTAMP WHERE id_sesion = s.id_sesion;
    RETURN QUERY
        SELECT u.id_usuario, u.nombre || ' ' || u.apellido, u.rol, u.unidad
        FROM usuario u WHERE u.id_usuario = s.id_usuario AND u.activo;
END;
$$;

-- Igual que fn_validar_sesion, pero sin renovar la actividad
-- (la usa la consulta automática de avisos cada 30 s).
CREATE OR REPLACE FUNCTION fn_consultar_sesion(p_token_hash VARCHAR)
RETURNS TABLE (id_usuario INTEGER, nombre_completo TEXT, rol tipo_rol, unidad tipo_unidad)
LANGUAGE plpgsql AS $$
DECLARE s sesion;
BEGIN
    SELECT * INTO s FROM sesion WHERE token_hash = p_token_hash AND activa;
    IF NOT FOUND THEN
        RETURN;
    END IF;
    IF s.ultima_actividad < CURRENT_TIMESTAMP - INTERVAL '30 minutes' THEN
        UPDATE sesion SET activa = FALSE WHERE id_sesion = s.id_sesion;
        RETURN;
    END IF;
    RETURN QUERY
        SELECT u.id_usuario, u.nombre || ' ' || u.apellido, u.rol, u.unidad
        FROM usuario u WHERE u.id_usuario = s.id_usuario AND u.activo;
END;
$$;

-- Cierre de sesión voluntario.
CREATE OR REPLACE PROCEDURE sp_cerrar_sesion(p_token_hash VARCHAR)
LANGUAGE sql AS $$
    UPDATE sesion SET activa = FALSE WHERE token_hash = p_token_hash AND activa;
$$;

-- Cierra todas las sesiones inactivas y devuelve cuántas cerró (tarea de mantenimiento).
CREATE OR REPLACE FUNCTION fn_cerrar_sesiones_inactivas()
RETURNS INTEGER LANGUAGE plpgsql AS $$
DECLARE v_total INTEGER;
BEGIN
    UPDATE sesion SET activa = FALSE
     WHERE activa AND ultima_actividad < CURRENT_TIMESTAMP - INTERVAL '30 minutes';
    GET DIAGNOSTICS v_total = ROW_COUNT;
    RETURN v_total;
END;
$$;

-- ---------------------------------------------------------------------
-- 4. OPERACIONES DEL NEGOCIO (p_fecha solo se usa en los datos de prueba)
-- ---------------------------------------------------------------------

-- Registra la incidencia en "recibida" con su comprobante, primer historial y aviso
-- a los supervisores. Las fotos se agregan después en la misma transacción.
-- Si la registra el supervisor, puede indicar la cuenta o el nombre del ordenanza.
CREATE OR REPLACE FUNCTION fn_registrar_incidencia(
    p_id_usuario_ingreso     INTEGER,
    p_id_categoria           INTEGER,
    p_id_ubicacion           INTEGER,
    p_descripcion            TEXT,
    p_departamento           VARCHAR,
    p_id_usuario_reportante  INTEGER   DEFAULT NULL,
    p_nombre_externo         VARCHAR   DEFAULT NULL,
    p_fecha                  TIMESTAMP DEFAULT NULL)
RETURNS INTEGER LANGUAGE plpgsql AS $$
DECLARE
    v_inicio      TIMESTAMPTZ := clock_timestamp();
    u             usuario     := fn_usuario_activo(p_id_usuario_ingreso);
    v_fecha       TIMESTAMP   := COALESCE(p_fecha, CURRENT_TIMESTAMP);
    v_reportante  INTEGER;
    v_externo     VARCHAR;
    v_propuesta   nivel_urgencia;
    v_categoria   VARCHAR;
    v_id          INTEGER;
    v_ref         VARCHAR;
BEGIN
    IF p_id_categoria IS NULL THEN
        RAISE EXCEPTION 'Falta el campo obligatorio: categoría del daño.' USING ERRCODE = 'P0422';
    END IF;
    IF p_id_ubicacion IS NULL THEN
        RAISE EXCEPTION 'Falta el campo obligatorio: ubicación.' USING ERRCODE = 'P0422';
    END IF;
    IF p_descripcion IS NULL OR btrim(p_descripcion) = '' THEN
        RAISE EXCEPTION 'Falta el campo obligatorio: descripción.' USING ERRCODE = 'P0422';
    END IF;
    IF p_departamento IS NULL OR btrim(p_departamento) = '' THEN
        RAISE EXCEPTION 'Falta el campo obligatorio: departamento o unidad.' USING ERRCODE = 'P0422';
    END IF;

    IF u.rol = 'reportante' THEN
        v_reportante := u.id_usuario;
    ELSIF u.rol = 'supervisor' THEN
        v_externo := NULLIF(btrim(p_nombre_externo), '');
        IF p_id_usuario_reportante IS NOT NULL AND v_externo IS NOT NULL THEN
            RAISE EXCEPTION 'Indique la cuenta del ordenanza o su nombre, pero no ambos.' USING ERRCODE = 'P0422';
        END IF;
        IF p_id_usuario_reportante IS NOT NULL AND NOT EXISTS (
               SELECT 1 FROM usuario WHERE id_usuario = p_id_usuario_reportante AND activo AND rol = 'reportante') THEN
            RAISE EXCEPTION 'La cuenta indicada no existe, está desactivada o no es de reportante.' USING ERRCODE = 'P0422';
        END IF;
        v_reportante := COALESCE(p_id_usuario_reportante, CASE WHEN v_externo IS NULL THEN u.id_usuario END);
    ELSE
        RAISE EXCEPTION 'Solo el reportante o el supervisor pueden registrar incidencias.' USING ERRCODE = 'P0403';
    END IF;

    SELECT c.urgencia_sugerida, c.nombre INTO v_propuesta, v_categoria
    FROM categoria_dano c WHERE c.id_categoria = p_id_categoria AND c.activo;
    IF v_categoria IS NULL THEN
        RAISE EXCEPTION 'La categoría seleccionada no existe o no está activa.' USING ERRCODE = 'P0422';
    END IF;
    IF NOT EXISTS (SELECT 1 FROM ubicacion ub JOIN edificio e ON e.id_edificio = ub.id_edificio
                   WHERE ub.id_ubicacion = p_id_ubicacion AND ub.activo AND e.activo) THEN
        RAISE EXCEPTION 'La ubicación seleccionada no existe o no está activa.' USING ERRCODE = 'P0422';
    END IF;

    v_ref := fn_siguiente_referencia(EXTRACT(YEAR FROM v_fecha)::INTEGER);

    INSERT INTO incidencia (numero_referencia, id_usuario_reportante, nombre_reportante_externo,
                            id_usuario_ingreso, departamento, id_categoria, id_ubicacion,
                            estado, urgencia_propuesta, descripcion, fecha_registro)
    VALUES (v_ref, v_reportante, v_externo, u.id_usuario, btrim(p_departamento),
            p_id_categoria, p_id_ubicacion, 'recibida', v_propuesta, btrim(p_descripcion), v_fecha)
    RETURNING id_incidencia INTO v_id;

    INSERT INTO historial_estado (id_incidencia, id_usuario, estado_anterior, estado_nuevo, fecha_cambio, comentario)
    VALUES (v_id, u.id_usuario, NULL, 'recibida', v_fecha, 'Registro de la incidencia');

    PERFORM fn_notificar_supervisores(
        v_id,
        CASE WHEN v_propuesta = 'alta' THEN 'emergencia' ELSE 'nuevo_reporte' END::tipo_notificacion,
        CASE WHEN v_propuesta = 'alta'
             THEN 'EMERGENCIA: nuevo reporte ' || v_ref || ' de ' || v_categoria || ' con urgencia alta propuesta.'
             ELSE 'Nuevo reporte ' || v_ref || ' (' || v_categoria || ').' END,
        u.id_usuario, v_fecha);

    INSERT INTO comprobante (id_incidencia, fecha_hora_emision, tiempo_generacion_ms)
    VALUES (v_id, v_fecha, GREATEST(0, (EXTRACT(EPOCH FROM clock_timestamp() - v_inicio) * 1000)::INTEGER));

    RETURN v_id;
END;
$$;

-- Agrega una fotografía; solo quien registró la incidencia y mientras siga "recibida".
CREATE OR REPLACE FUNCTION fn_agregar_evidencia(
    p_id_incidencia  INTEGER,
    p_id_usuario     INTEGER,
    p_nombre_archivo VARCHAR,
    p_ruta_archivo   VARCHAR,
    p_formato        formato_imagen,
    p_tamano_bytes   INTEGER,
    p_fecha          TIMESTAMP DEFAULT NULL)
RETURNS INTEGER LANGUAGE plpgsql AS $$
DECLARE
    i    incidencia;
    v_id INTEGER;
BEGIN
    PERFORM fn_usuario_activo(p_id_usuario);
    SELECT * INTO i FROM incidencia WHERE id_incidencia = p_id_incidencia;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La incidencia % no existe.', p_id_incidencia USING ERRCODE = 'P0404';
    END IF;
    IF i.id_usuario_ingreso <> p_id_usuario THEN
        RAISE EXCEPTION 'Solo quien registró la incidencia puede adjuntar fotografías.' USING ERRCODE = 'P0403';
    END IF;
    IF i.estado <> 'recibida' THEN
        RAISE EXCEPTION 'Solo se adjuntan fotografías a una incidencia en estado recibida.' USING ERRCODE = 'P0409';
    END IF;
    IF p_formato IS NULL THEN
        RAISE EXCEPTION 'Formato no permitido: solo se aceptan imágenes JPG, PNG o WebP.' USING ERRCODE = 'P0422';
    END IF;
    IF p_tamano_bytes IS NULL OR p_tamano_bytes > 5242880 THEN
        RAISE EXCEPTION 'La fotografía supera el tamaño máximo de 5 MB.' USING ERRCODE = 'P0422';
    END IF;
    INSERT INTO evidencia (id_incidencia, nombre_archivo, ruta_archivo, formato, tamano_bytes, fecha_subida)
    VALUES (p_id_incidencia, p_nombre_archivo, p_ruta_archivo, p_formato, p_tamano_bytes,
            COALESCE(p_fecha, CURRENT_TIMESTAMP))
    RETURNING id_evidencia INTO v_id;
    RETURN v_id;
END;
$$;

-- Asigna la urgencia (supervisor) o la reajusta (administrador) y la guarda en la bitácora.
CREATE OR REPLACE PROCEDURE sp_asignar_urgencia(
    p_id_incidencia INTEGER,
    p_nivel         nivel_urgencia,
    p_id_usuario    INTEGER,
    p_fecha         TIMESTAMP DEFAULT NULL)
LANGUAGE plpgsql AS $$
DECLARE
    u usuario := fn_usuario_activo(p_id_usuario);
    i incidencia;
BEGIN
    SELECT * INTO i FROM incidencia WHERE id_incidencia = p_id_incidencia FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La incidencia % no existe.', p_id_incidencia USING ERRCODE = 'P0404';
    END IF;
    IF p_nivel IS NULL THEN
        RAISE EXCEPTION 'Falta el campo obligatorio: nivel de urgencia.' USING ERRCODE = 'P0422';
    END IF;
    IF u.rol = 'administrador' THEN
        IF NOT fn_puede_ver(u.id_usuario, p_id_incidencia) THEN
            RAISE EXCEPTION 'La incidencia no pertenece a su unidad.' USING ERRCODE = 'P0403';
        END IF;
        IF i.urgencia IS NULL THEN
            RAISE EXCEPTION 'El supervisor debe asignar la urgencia primero; el administrador solo puede reajustarla.'
                USING ERRCODE = 'P0409';
        END IF;
    ELSIF u.rol <> 'supervisor' THEN
        RAISE EXCEPTION 'No tiene permiso para asignar la urgencia.' USING ERRCODE = 'P0403';
    END IF;
    IF i.estado IN ('finalizada', 'descartada') THEN
        RAISE EXCEPTION 'No se cambia la urgencia de una incidencia cerrada.' USING ERRCODE = 'P0409';
    END IF;
    IF i.urgencia IS NOT DISTINCT FROM p_nivel THEN
        RAISE EXCEPTION 'La incidencia ya tiene urgencia %.', p_nivel USING ERRCODE = 'P0409';
    END IF;

    UPDATE incidencia SET urgencia = p_nivel WHERE id_incidencia = p_id_incidencia;
    INSERT INTO historial_urgencia (id_incidencia, id_usuario, urgencia_anterior, urgencia_nueva, fecha_cambio)
    VALUES (p_id_incidencia, u.id_usuario, i.urgencia, p_nivel, COALESCE(p_fecha, CURRENT_TIMESTAMP));
END;
$$;

-- Redirige (supervisor) o delega a Mantenimiento (Desarrollo Físico) una incidencia recibida.
CREATE OR REPLACE PROCEDURE sp_redirigir(
    p_id_incidencia INTEGER,
    p_unidad        tipo_unidad,
    p_id_usuario    INTEGER,
    p_fecha         TIMESTAMP DEFAULT NULL)
LANGUAGE plpgsql AS $$
DECLARE
    u      usuario := fn_usuario_activo(p_id_usuario);
    i      incidencia;
    v_tipo tipo_redireccion;
BEGIN
    SELECT * INTO i FROM incidencia WHERE id_incidencia = p_id_incidencia FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La incidencia % no existe.', p_id_incidencia USING ERRCODE = 'P0404';
    END IF;
    IF p_unidad IS NULL THEN
        RAISE EXCEPTION 'Falta el campo obligatorio: unidad.' USING ERRCODE = 'P0422';
    END IF;

    IF u.rol = 'supervisor' THEN
        v_tipo := 'redireccion';
    ELSIF u.rol = 'administrador' AND u.unidad = 'Desarrollo Físico'
          AND i.unidad_destino = 'Desarrollo Físico' AND p_unidad = 'Mantenimiento' THEN
        v_tipo := 'delegacion';
    ELSE
        RAISE EXCEPTION 'No tiene permiso para redirigir esta incidencia.' USING ERRCODE = 'P0403';
    END IF;
    IF i.estado <> 'recibida' THEN
        RAISE EXCEPTION 'Solo se puede redirigir o delegar una incidencia en estado recibida.' USING ERRCODE = 'P0409';
    END IF;
    IF i.unidad_destino IS NOT DISTINCT FROM p_unidad THEN
        RAISE EXCEPTION 'La incidencia ya está dirigida a %.', p_unidad USING ERRCODE = 'P0409';
    END IF;

    UPDATE incidencia SET unidad_destino = p_unidad WHERE id_incidencia = p_id_incidencia;
    INSERT INTO redireccion (id_incidencia, id_usuario, tipo, unidad_origen, unidad_destino, fecha)
    VALUES (p_id_incidencia, u.id_usuario, v_tipo, i.unidad_destino, p_unidad, COALESCE(p_fecha, CURRENT_TIMESTAMP));

    IF v_tipo = 'delegacion' THEN
        PERFORM fn_notificar_supervisores(p_id_incidencia, 'delegacion',
            'Desarrollo Físico delegó la incidencia ' || i.numero_referencia || ' a Mantenimiento.',
            u.id_usuario, p_fecha);
    END IF;
END;
$$;

-- Cambia el estado validando quién puede hacer cada transición, exige criterio de
-- cierre al finalizar o descartar y avisa a los supervisores.
CREATE OR REPLACE PROCEDURE sp_cambiar_estado(
    p_id_incidencia INTEGER,
    p_estado_nuevo  estado_incidencia,
    p_id_usuario    INTEGER,
    p_criterio      TEXT      DEFAULT NULL,
    p_comentario    VARCHAR   DEFAULT NULL,
    p_fecha         TIMESTAMP DEFAULT NULL)
LANGUAGE plpgsql AS $$
DECLARE
    u              usuario   := fn_usuario_activo(p_id_usuario);
    v_fecha        TIMESTAMP := COALESCE(p_fecha, CURRENT_TIMESTAMP);
    i              incidencia;
    v_admin_unidad BOOLEAN;
    v_permitido    BOOLEAN;
    v_comentario   VARCHAR(300) := NULLIF(btrim(p_comentario), '');
BEGIN
    SELECT * INTO i FROM incidencia WHERE id_incidencia = p_id_incidencia FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La incidencia % no existe.', p_id_incidencia USING ERRCODE = 'P0404';
    END IF;
    IF p_estado_nuevo IS NULL THEN
        RAISE EXCEPTION 'Falta el campo obligatorio: estado nuevo.' USING ERRCODE = 'P0422';
    END IF;

    v_admin_unidad := u.rol = 'administrador' AND i.unidad_destino IS NOT DISTINCT FROM u.unidad;

    v_permitido := CASE
        WHEN i.estado = 'recibida'   AND p_estado_nuevo = 'asignada'   THEN v_admin_unidad
        WHEN i.estado = 'recibida'   AND p_estado_nuevo = 'descartada' THEN
             (u.rol = 'supervisor' AND i.unidad_destino IS NULL) OR v_admin_unidad
        WHEN i.estado = 'asignada'   AND p_estado_nuevo IN ('en proceso', 'descartada') THEN v_admin_unidad
        WHEN i.estado = 'en proceso' AND p_estado_nuevo IN ('finalizada', 'descartada') THEN v_admin_unidad
        WHEN i.estado IN ('finalizada', 'descartada') AND p_estado_nuevo = 'en proceso' THEN u.rol = 'supervisor'
    END;
    IF v_permitido IS NULL THEN
        RAISE EXCEPTION 'Transición no permitida: de "%" a "%".', i.estado, p_estado_nuevo USING ERRCODE = 'P0409';
    ELSIF NOT v_permitido THEN
        RAISE EXCEPTION 'No tiene permiso para cambiar la incidencia de "%" a "%".', i.estado, p_estado_nuevo
            USING ERRCODE = 'P0403';
    END IF;

    IF p_estado_nuevo IN ('finalizada', 'descartada') THEN
        IF p_criterio IS NULL OR char_length(btrim(p_criterio)) < 10 THEN
            RAISE EXCEPTION 'El criterio de cierre debe tener al menos 10 caracteres.' USING ERRCODE = 'P0422';
        END IF;
        UPDATE incidencia
           SET estado = p_estado_nuevo, criterio_cierre = btrim(p_criterio), fecha_cierre = v_fecha
         WHERE id_incidencia = p_id_incidencia;
        v_comentario := COALESCE(v_comentario, left('Criterio de cierre: ' || btrim(p_criterio), 300));

    ELSIF i.estado IN ('finalizada', 'descartada') THEN
        IF i.unidad_destino IS NULL THEN
            RAISE EXCEPTION 'La incidencia se descartó antes de redirigirla; no hay unidad que la atienda si se reabre.'
                USING ERRCODE = 'P0409';
        END IF;
        IF i.estado = 'finalizada' AND NOT EXISTS (
               SELECT 1 FROM conformidad c
               WHERE c.id_incidencia = i.id_incidencia AND NOT c.conforme AND c.fecha >= i.fecha_cierre) THEN
            RAISE EXCEPTION 'Para reabrir una incidencia finalizada registre la conformidad como no conforme.'
                USING ERRCODE = 'P0409';
        END IF;
        UPDATE incidencia
           SET estado = p_estado_nuevo, criterio_cierre = NULL, fecha_cierre = NULL
         WHERE id_incidencia = p_id_incidencia;
        v_comentario := left(COALESCE(v_comentario || ' | ', '') || 'Reapertura. Criterio anterior: ' || i.criterio_cierre, 300);

    ELSE
        UPDATE incidencia SET estado = p_estado_nuevo WHERE id_incidencia = p_id_incidencia;
    END IF;

    INSERT INTO historial_estado (id_incidencia, id_usuario, estado_anterior, estado_nuevo, fecha_cambio, comentario)
    VALUES (p_id_incidencia, u.id_usuario, i.estado, p_estado_nuevo, v_fecha, v_comentario);

    PERFORM fn_notificar_supervisores(p_id_incidencia, 'cambio_estado',
        'La incidencia ' || i.numero_referencia || ' pasó de ' || i.estado || ' a ' || p_estado_nuevo || '.',
        u.id_usuario, v_fecha);
END;
$$;

-- Conformidad del supervisor sobre una incidencia finalizada.
-- Si no está conforme, la incidencia se reabre en "en proceso".
CREATE OR REPLACE PROCEDURE sp_registrar_conformidad(
    p_id_incidencia INTEGER,
    p_conforme      BOOLEAN,
    p_id_usuario    INTEGER,
    p_observacion   VARCHAR   DEFAULT NULL,
    p_fecha         TIMESTAMP DEFAULT NULL)
LANGUAGE plpgsql AS $$
DECLARE
    u       usuario   := fn_usuario_activo(p_id_usuario);
    v_fecha TIMESTAMP := COALESCE(p_fecha, CURRENT_TIMESTAMP);
    v_obs   VARCHAR   := NULLIF(btrim(p_observacion), '');
    i       incidencia;
BEGIN
    IF u.rol <> 'supervisor' THEN
        RAISE EXCEPTION 'Solo el supervisor registra la conformidad.' USING ERRCODE = 'P0403';
    END IF;
    SELECT * INTO i FROM incidencia WHERE id_incidencia = p_id_incidencia FOR UPDATE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'La incidencia % no existe.', p_id_incidencia USING ERRCODE = 'P0404';
    END IF;
    IF i.estado <> 'finalizada' THEN
        RAISE EXCEPTION 'Solo se registra conformidad sobre incidencias finalizadas.' USING ERRCODE = 'P0409';
    END IF;
    IF EXISTS (SELECT 1 FROM conformidad c WHERE c.id_incidencia = i.id_incidencia AND c.fecha >= i.fecha_cierre) THEN
        RAISE EXCEPTION 'La conformidad de este cierre ya fue registrada.' USING ERRCODE = 'P0409';
    END IF;
    IF p_conforme IS NULL THEN
        RAISE EXCEPTION 'Indique si el trabajo quedó conforme.' USING ERRCODE = 'P0422';
    END IF;
    IF NOT p_conforme AND v_obs IS NULL THEN
        RAISE EXCEPTION 'Indique en la observación qué falta o qué sigue mal.' USING ERRCODE = 'P0422';
    END IF;
    IF v_fecha < i.fecha_cierre THEN
        RAISE EXCEPTION 'La conformidad no puede ser anterior al cierre.' USING ERRCODE = 'P0422';
    END IF;

    INSERT INTO conformidad (id_incidencia, id_usuario, conforme, observacion, fecha)
    VALUES (p_id_incidencia, u.id_usuario, p_conforme, v_obs, v_fecha);

    IF NOT p_conforme THEN
        CALL sp_cambiar_estado(p_id_incidencia, 'en proceso', u.id_usuario, NULL,
                               left('No conforme: ' || v_obs, 150), v_fecha);
    END IF;
END;
$$;

-- Marca como leída una notificación, o todas las del usuario si p_id_notificacion es NULL.
CREATE OR REPLACE PROCEDURE sp_marcar_notificaciones_leidas(p_id_usuario INTEGER, p_id_notificacion INTEGER DEFAULT NULL)
LANGUAGE sql AS $$
    UPDATE notificacion SET leida = TRUE
     WHERE id_usuario = p_id_usuario AND NOT leida
       AND (p_id_notificacion IS NULL OR id_notificacion = p_id_notificacion);
$$;

-- ---------------------------------------------------------------------
-- 5. VISTAS
-- ---------------------------------------------------------------------

-- Detalle completo de cada incidencia; base del panel y de las consultas.
CREATE OR REPLACE VIEW v_incidencia AS
SELECT i.id_incidencia,
       i.numero_referencia,
       c.id_categoria,
       c.nombre                                         AS categoria,
       e.id_edificio,
       e.nombre                                         AS edificio,
       ub.id_ubicacion,
       ub.nombre                                        AS espacio,
       e.nombre || ' - ' || ub.nombre                   AS ubicacion,
       i.estado,
       i.urgencia,
       i.urgencia_propuesta,
       COALESCE(i.urgencia, i.urgencia_propuesta)       AS urgencia_efectiva,
       i.unidad_destino,
       COALESCE(i.unidad_destino::TEXT, 'Sin redirigir') AS unidad_mostrada,
       i.id_usuario_reportante,
       COALESCE(ur.nombre || ' ' || ur.apellido, i.nombre_reportante_externo) AS reportante,
       (i.id_usuario_reportante IS NULL)                AS reportante_sin_cuenta,
       i.id_usuario_ingreso,
       ui.nombre || ' ' || ui.apellido                  AS ingresado_por,
       i.departamento,
       i.descripcion,
       i.fecha_registro,
       i.criterio_cierre,
       i.fecha_cierre,
       co.fecha_hora_emision                            AS fecha_comprobante,
       co.tiempo_generacion_ms,
       (SELECT count(*) FROM evidencia ev WHERE ev.id_incidencia = i.id_incidencia) AS total_fotos,
       CASE WHEN i.estado <> 'finalizada' THEN NULL
            WHEN EXISTS (SELECT 1 FROM conformidad cf
                         WHERE cf.id_incidencia = i.id_incidencia AND cf.conforme AND cf.fecha >= i.fecha_cierre)
                 THEN 'Conforme'
            ELSE 'Pendiente' END                        AS conformidad
FROM incidencia i
JOIN categoria_dano  c  ON c.id_categoria  = i.id_categoria
JOIN ubicacion       ub ON ub.id_ubicacion = i.id_ubicacion
JOIN edificio        e  ON e.id_edificio   = ub.id_edificio
JOIN usuario         ui ON ui.id_usuario   = i.id_usuario_ingreso
LEFT JOIN usuario    ur ON ur.id_usuario   = i.id_usuario_reportante
LEFT JOIN comprobante co ON co.id_incidencia = i.id_incidencia;

-- Línea de tiempo: estados, urgencias, redirecciones y conformidades.
CREATE OR REPLACE VIEW v_linea_tiempo AS
SELECT h.id_incidencia, h.fecha_cambio AS fecha, 'estado'::VARCHAR AS tipo,
       COALESCE(h.estado_anterior::TEXT, 'nueva') || ' → ' || h.estado_nuevo AS detalle,
       u.nombre || ' ' || u.apellido AS usuario, h.comentario
FROM historial_estado h
JOIN usuario u ON u.id_usuario = h.id_usuario
UNION ALL
SELECT hu.id_incidencia, hu.fecha_cambio, 'urgencia',
       COALESCE(hu.urgencia_anterior::TEXT, 'sin asignar') || ' → ' || hu.urgencia_nueva,
       u.nombre || ' ' || u.apellido, NULL
FROM historial_urgencia hu
JOIN usuario u ON u.id_usuario = hu.id_usuario
UNION ALL
SELECT r.id_incidencia, r.fecha, r.tipo::VARCHAR,
       COALESCE(r.unidad_origen::TEXT, 'sin unidad') || ' → ' || r.unidad_destino,
       u.nombre || ' ' || u.apellido, NULL
FROM redireccion r
JOIN usuario u ON u.id_usuario = r.id_usuario
UNION ALL
SELECT c.id_incidencia, c.fecha, 'conformidad',
       CASE WHEN c.conforme THEN 'Conforme' ELSE 'No conforme' END,
       u.nombre || ' ' || u.apellido, c.observacion
FROM conformidad c
JOIN usuario u ON u.id_usuario = c.id_usuario;

-- Lista de cuentas sin el hash de la contraseña.
CREATE OR REPLACE VIEW v_usuario AS
SELECT id_usuario, nombre, apellido, nombre || ' ' || apellido AS nombre_completo, correo,
       departamento, rol, tipo_comunidad, unidad, activo, fecha_registro
FROM usuario;

-- ---------------------------------------------------------------------
-- 6. CONSULTAS (respetan la visibilidad por rol y unidad)
-- ---------------------------------------------------------------------

-- Panel según rol y unidad, con filtros opcionales (NULL = sin filtro).
CREATE OR REPLACE FUNCTION fn_panel(
    p_id_usuario    INTEGER,
    p_urgencia      nivel_urgencia    DEFAULT NULL,
    p_estado        estado_incidencia DEFAULT NULL,
    p_unidad        tipo_unidad       DEFAULT NULL,
    p_sin_redirigir BOOLEAN           DEFAULT FALSE,
    p_desde         DATE              DEFAULT NULL,
    p_hasta         DATE              DEFAULT NULL)
RETURNS SETOF v_incidencia LANGUAGE plpgsql STABLE AS $$
DECLARE v_unidades tipo_unidad[] := fn_unidades_visibles(p_id_usuario, 'al panel de incidencias');
BEGIN
    RETURN QUERY
        SELECT v.* FROM v_incidencia v
        WHERE (v_unidades IS NULL OR v.unidad_destino = ANY (v_unidades))
          AND (p_urgencia IS NULL OR v.urgencia = p_urgencia)
          AND (p_estado   IS NULL OR v.estado   = p_estado)
          AND (p_unidad   IS NULL OR v.unidad_destino = p_unidad)
          AND (NOT p_sin_redirigir OR v.unidad_destino IS NULL)
          AND (p_desde IS NULL OR v.fecha_registro >= p_desde)
          AND (p_hasta IS NULL OR v.fecha_registro <  p_hasta + 1)
        ORDER BY v.urgencia_efectiva DESC NULLS LAST, v.fecha_registro ASC;
END;
$$;

-- Detalle de una incidencia; acceso denegado si no le corresponde.
CREATE OR REPLACE FUNCTION fn_detalle_incidencia(p_id_usuario INTEGER, p_id_incidencia INTEGER)
RETURNS SETOF v_incidencia LANGUAGE plpgsql STABLE AS $$
BEGIN
    PERFORM fn_usuario_activo(p_id_usuario);
    IF NOT EXISTS (SELECT 1 FROM incidencia WHERE id_incidencia = p_id_incidencia) THEN
        RAISE EXCEPTION 'La incidencia % no existe.', p_id_incidencia USING ERRCODE = 'P0404';
    END IF;
    IF NOT fn_puede_ver(p_id_usuario, p_id_incidencia) THEN
        RAISE EXCEPTION 'Acceso denegado: no tiene permiso para ver esta incidencia.' USING ERRCODE = 'P0403';
    END IF;
    RETURN QUERY SELECT v.* FROM v_incidencia v WHERE v.id_incidencia = p_id_incidencia;
END;
$$;

-- Fotografías de una incidencia.
CREATE OR REPLACE FUNCTION fn_evidencias(p_id_usuario INTEGER, p_id_incidencia INTEGER)
RETURNS SETOF evidencia LANGUAGE plpgsql STABLE AS $$
BEGIN
    IF NOT fn_puede_ver(p_id_usuario, p_id_incidencia) THEN
        RAISE EXCEPTION 'Acceso denegado: no tiene permiso para ver esta incidencia.' USING ERRCODE = 'P0403';
    END IF;
    RETURN QUERY SELECT * FROM evidencia WHERE id_incidencia = p_id_incidencia ORDER BY id_evidencia;
END;
$$;

-- Línea de tiempo de una incidencia.
CREATE OR REPLACE FUNCTION fn_linea_tiempo(p_id_usuario INTEGER, p_id_incidencia INTEGER)
RETURNS SETOF v_linea_tiempo LANGUAGE plpgsql STABLE AS $$
BEGIN
    IF NOT fn_puede_ver(p_id_usuario, p_id_incidencia) THEN
        RAISE EXCEPTION 'Acceso denegado: no tiene permiso para ver esta incidencia.' USING ERRCODE = 'P0403';
    END IF;
    RETURN QUERY SELECT * FROM v_linea_tiempo WHERE id_incidencia = p_id_incidencia ORDER BY fecha, tipo;
END;
$$;

-- Incidencias que el usuario reportó o ingresó.
CREATE OR REPLACE FUNCTION fn_mis_incidencias(p_id_usuario INTEGER)
RETURNS SETOF v_incidencia LANGUAGE plpgsql STABLE AS $$
BEGIN
    PERFORM fn_usuario_activo(p_id_usuario);
    RETURN QUERY
        SELECT v.* FROM v_incidencia v
        WHERE v.id_usuario_reportante = p_id_usuario
        UNION
        SELECT v.* FROM v_incidencia v
        WHERE v.id_usuario_ingreso = p_id_usuario
        ORDER BY fecha_registro DESC;
END;
$$;

-- Historial filtrado por edificio, tipo de daño y rango de fechas.
CREATE OR REPLACE FUNCTION fn_historial(
    p_id_usuario   INTEGER,
    p_id_edificio  INTEGER DEFAULT NULL,
    p_id_categoria INTEGER DEFAULT NULL,
    p_desde        DATE    DEFAULT NULL,
    p_hasta        DATE    DEFAULT NULL)
RETURNS SETOF v_incidencia LANGUAGE plpgsql STABLE AS $$
DECLARE v_unidades tipo_unidad[] := fn_unidades_visibles(p_id_usuario, 'al historial');
BEGIN
    RETURN QUERY
        SELECT v.* FROM v_incidencia v
        WHERE (v_unidades IS NULL OR v.unidad_destino = ANY (v_unidades))
          AND (p_id_edificio  IS NULL OR v.id_edificio  = p_id_edificio)
          AND (p_id_categoria IS NULL OR v.id_categoria = p_id_categoria)
          AND (p_desde IS NULL OR v.fecha_registro >= p_desde)
          AND (p_hasta IS NULL OR v.fecha_registro <  p_hasta + 1)
        ORDER BY v.fecha_registro DESC;
END;
$$;

-- Cantidad de incidencias agrupadas por categoría, edificio, ubicación o estado.
CREATE OR REPLACE FUNCTION fn_estadisticas(
    p_id_usuario INTEGER,
    p_agrupar    VARCHAR,
    p_desde      DATE DEFAULT NULL,
    p_hasta      DATE DEFAULT NULL)
RETURNS TABLE (grupo VARCHAR, cantidad BIGINT) LANGUAGE plpgsql STABLE AS $$
BEGIN
    IF lower(p_agrupar) NOT IN ('categoria', 'edificio', 'ubicacion', 'estado') THEN
        RAISE EXCEPTION 'Agrupación no válida. Use categoria, edificio, ubicacion o estado.' USING ERRCODE = 'P0422';
    END IF;
    RETURN QUERY
        SELECT (CASE lower(p_agrupar)
                    WHEN 'categoria' THEN h.categoria
                    WHEN 'edificio'  THEN h.edificio
                    WHEN 'ubicacion' THEN h.ubicacion
                    ELSE h.estado::TEXT END)::VARCHAR AS grupo,
               count(*) AS cantidad
        FROM fn_historial(p_id_usuario, NULL, NULL, p_desde, p_hasta) h
        GROUP BY 1
        ORDER BY 2 DESC, 1;
END;
$$;

-- Daños recurrentes: 2 o más del mismo tipo en el mismo edificio.
CREATE OR REPLACE FUNCTION fn_recurrentes(
    p_id_usuario INTEGER,
    p_desde      DATE DEFAULT NULL,
    p_hasta      DATE DEFAULT NULL)
RETURNS TABLE (edificio VARCHAR, categoria VARCHAR, cantidad BIGINT, recurrente BOOLEAN)
LANGUAGE sql STABLE AS $$
    SELECT h.edificio, h.categoria, count(*), count(*) >= 2
    FROM fn_historial(p_id_usuario, NULL, NULL, p_desde, p_hasta) h
    GROUP BY h.edificio, h.categoria
    ORDER BY count(*) DESC, h.edificio, h.categoria;
$$;

-- Últimas 100 notificaciones del usuario.
CREATE OR REPLACE FUNCTION fn_notificaciones(p_id_usuario INTEGER, p_solo_no_leidas BOOLEAN DEFAULT FALSE)
RETURNS TABLE (id_notificacion INTEGER, id_incidencia INTEGER, numero_referencia VARCHAR,
               tipo tipo_notificacion, mensaje VARCHAR, leida BOOLEAN, fecha_creacion TIMESTAMP)
LANGUAGE sql STABLE AS $$
    SELECT n.id_notificacion, n.id_incidencia, i.numero_referencia, n.tipo, n.mensaje, n.leida, n.fecha_creacion
    FROM notificacion n
    JOIN incidencia i ON i.id_incidencia = n.id_incidencia
    WHERE n.id_usuario = p_id_usuario
      AND (NOT p_solo_no_leidas OR NOT n.leida)
    ORDER BY n.fecha_creacion DESC
    LIMIT 100;
$$;
