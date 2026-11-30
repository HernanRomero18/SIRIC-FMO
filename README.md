# Sistema de Reporte y Seguimiento de Incidencias de Infraestructura (UES-FMO)

Aplicación web para que estudiantes, docentes, personal administrativo y ordenanzas de la Facultad Multidisciplinaria Oriental reporten daños de infraestructura con fotografía, y para que Servicios Generales, Desarrollo Físico y Mantenimiento les den seguimiento hasta cerrarlos.

| Capa : Tecnología |
| Frontend : Angular 18 (componentes standalone con plantillas `.html`, rutas con carga diferida, signals, HttpClient), servido con Nginx |
| API REST : ASP.NET Core 8 con Entity Framework Core 8 (`AppDbContext`, un modelo por tabla, DTOs, `SqlQuery`) y Npgsql |
| Base de datos : PostgreSQL 17 (tipos ENUM, funciones, procedimientos almacenados, triggers y vistas) |

### Estructura del proyecto

```
backend/
├── Program.cs                 # Registro de AppDbContext (EF Core), CORS y manejo global de errores
├── Data/AppDbContext.cs       # Mapeo Fluent API de las 14 tablas y sus relaciones
├── Models/                    # Un modelo por tabla (UsuarioModel, IncidenciaModel... 14 clases)
├── Dtos/                      # Solicitudes.cs (lo que llega), Respuestas.cs (lo que se devuelve), FilasSql.cs
├── Controllers/               # 6 controladores; cada uno recibe AppDbContext en su constructor
├── Filters/                   # [RequiereSesion]: valida la sesión antes de cada acción
└── Helpers/                   # Funciones de apoyo: token de sesión, permisos por rol, fotografías, errores SQL

frontend/src/app/
├── app.config.ts / app.routes.ts   # HttpClient + interceptor; rutas con carga diferida y guards por rol
├── core/                           # api.service.ts (consumo de la API), auth.service.ts, auth.interceptor.ts, guards.ts, models.ts
├── shared/                         # navbar y footer
└── pages/                          # una carpeta por pantalla: componente .ts + plantilla .html
```

## 1. Instalación con Docker (recomendada)

Requisitos: Docker Desktop

```bash
docker compose -f docker-compose.yml up --build -d
```

Al terminar quedan tres contenedores:

| Servicio | Dirección |
| Aplicación web | http://localhost:4200 |
| API REST | http://localhost:8080/api/health |
| PostgreSQL | `localhost:5432`, base `incidencias_fmo`, usuario `incidencias_user` |

La primera vez, PostgreSQL ejecuta automáticamente `database/01_esquema.sql` a `04_datos_prueba.sql` (estructura, lógica, catálogos, cuentas y 100 incidencias de prueba).

**Volver a crear la base desde cero**

```bash
docker compose -f docker-compose.yml down -v
docker compose -f docker-compose.yml up --build -d
```

`-v` borra los volúmenes de la base y de las fotografías. Sin `-v`, PostgreSQL no vuelve a ejecutar los scripts.


## 2. Uso

Todas las cuentas de prueba usan la contraseña **`Incidencias2026`**. La pantalla de inicio de sesión tiene botones de acceso rápido.

| Correo | Rol | Qué puede hacer |
|---|---|---|
| `docente@prueba.ues.edu.sv` | Reportante (docente) | Reportar daños con fotos, ver sus reportes y su avance |
| `estudiante@prueba.ues.edu.sv` | Reportante (estudiante) | Igual que el anterior |
| `ordenanza@prueba.ues.edu.sv` | Reportante (ordenanza) | Igual que el anterior |
| `administrativo@prueba.ues.edu.sv` | Reportante (personal administrativo) | Igual que el anterior |
| `supervisor@prueba.ues.edu.sv` | Supervisor (Servicios Generales) | Ver todas las incidencias, asignar urgencia, redirigir, descartar, registrar a nombre de un ordenanza, dar conformidad y reabrir |
| `admin.df@prueba.ues.edu.sv` | Administrador de Desarrollo Físico | Atender sus incidencias, delegar a Mantenimiento, ver las de ambas unidades y gestionar cuentas |
| `admin.mant@prueba.ues.edu.sv` | Administrador de Mantenimiento | Atender las incidencias de Mantenimiento |

## 3. API REST

Todas las rutas, salvo `login`, `register` y `health`, requieren el encabezado `Authorization: Bearer <token>`. Los errores responden JSON `{ "message": "..." }` en español.

| Verbo | Ruta | Descripción | Requisito |
| POST | `/api/auth/login` | Iniciar sesión; devuelve el token | RF-01 |
| POST | `/api/auth/register` | Crear cuenta de reportante (201) | RF-20 |
| GET | `/api/auth/me` | Usuario de la sesión y avisos sin leer | RF-01, RF-13 |
| DELETE | `/api/auth/sesion` | Cerrar sesión (204 No Content) | RF-01, RNF-07 |
| PATCH | `/api/auth/cambiar-contrasena` | Cambiar la contraseña propia | RF-01, RNF-09 |
| GET | `/api/catalogos` | Categorías, edificios, espacios, unidades | RF-03 |
| GET | `/api/incidencias/panel` | Panel según rol y unidad | RF-07, RN-08 |
| GET | `/api/incidencias/mias` | Incidencias que reportó la persona (reportante o supervisor) | RF-12 |
| GET | `/api/incidencias/historial` | Historial filtrado y recurrentes | RF-15, RF-17 |
| GET | `/api/incidencias/{id o referencia}` | Detalle, fotos, línea de tiempo y acciones permitidas | RF-11 |
| GET | `/api/incidencias/{id}/evidencias/{idEvidencia}` | Fotografía (solo si puede ver la incidencia) | RF-04, RN-08 |
| POST | `/api/incidencias` | Registrar incidencia con 1 a 5 fotos (201) | RF-03 a RF-06 |
| PATCH | `/api/incidencias/{id}/urgencia` | Asignar o reajustar urgencia | RF-08 |
| PATCH | `/api/incidencias/{id}/unidad` | Redirigir o delegar a una unidad | RF-19 |
| PATCH | `/api/incidencias/{id}/estado` | Cambiar estado (con criterio de cierre) | RF-09, RF-10 |
| POST | `/api/incidencias/{id}/conformidad` | Registrar conformidad (201) | RF-18 |
| GET | `/api/estadisticas` | Conteos por tipo, edificio, ubicación y estado | RF-16 |
| GET | `/api/notificaciones` | Avisos del usuario | RF-13 |
| PATCH | `/api/notificaciones/{id}/leer` | Marcar un aviso como leído | RF-13 |
| PATCH | `/api/notificaciones/leer-todas` | Marcar todos como leídos | RF-13 |
| GET | `/api/cuentas` | Listar cuentas | RF-21 |
| POST | `/api/cuentas` | Crear cuenta (201) | RF-21 |
| PUT | `/api/cuentas/{id}` | Modificar los datos de una cuenta | RF-21 |
| PATCH | `/api/cuentas/{id}/estado` | Desactivar o reactivar una cuenta | RF-21 |

La única ruta `DELETE` es la de cerrar sesión. Por la regla RN-05 ninguna incidencia ni cuenta se elimina físicamente: las cuentas se desactivan (`PATCH /api/cuentas/{id}/estado`) y las incidencias se descartan (`PATCH /api/incidencias/{id}/estado`).

Todas las rutas protegidas usan el filtro `[RequiereSesion]` (`backend/Filters/`), y los errores de la base se traducen a mensajes en español en un solo lugar (`Program.cs` + `Helpers/ErroresPostgres.cs`).

## 4. Base de datos

| Script | Contenido |
| `database/01_esquema.sql` | Tipos ENUM, 14 tablas, restricciones e índices |
| `database/02_logica.sql` | Funciones, procedimientos almacenados, triggers y vistas |
| `database/03_semilla.sql` | Categorías, edificios, espacios y cuentas iniciales |
| `database/04_datos_prueba.sql` | 100 incidencias de prueba |
| `database/demostraciones/05_transacciones.sql` | Demostración de transacciones, SAVEPOINT y aislamiento |
| `database/demostraciones/06_optimizacion.sql` | Análisis EXPLAIN y comparación de índices |

Los scripts de demostración se ejecutan a mano, por ejemplo:

```bash
docker exec -i postgres_db psql -U incidencias_user -d incidencias_fmo < database/demostraciones/05_transacciones.sql
docker exec -i postgres_db psql -U incidencias_user -d incidencias_fmo < database/demostraciones/06_optimizacion.sql
```