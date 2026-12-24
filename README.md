# MiPos

Sistema de punto de venta (POS) diseñado para restaurantes y establecimientos de comidas rápidas.

![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![C#](https://img.shields.io/badge/C%23-14-239120)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-18-336791)
![Status](https://img.shields.io/badge/Status-En%20desarrollo-orange)

## Acerca del proyecto

MiPos busca simplificar la operación diaria de los restaurantes mediante una plataforma que centraliza la gestión de pedidos, mesas, ventas, productos, pagos y caja.

El sistema está diseñado para operar en una red local sin depender permanentemente de una conexión a internet, manteniendo una arquitectura preparada para futuras modalidades de despliegue.

## Funcionalidades previstas

- Gestión de negocios y establecimientos.
- Usuarios, roles y permisos.
- Catálogo de productos, categorías y combos.
- Gestión de mesas y pedidos.
- Consumo en local, para llevar y domicilios.
- Ventas y métodos de pago.
- Apertura, movimientos y cierre de caja.
- Historial de ventas y reportes.
- Facturación electrónica.
- Inventario y control de existencias.

## Stack tecnológico

| Tecnología | Propósito |
|---|---|
| .NET 10 LTS | Plataforma de desarrollo |
| C# 14 | Lenguaje de programación |
| ASP.NET Core | API REST |
| Entity Framework Core | Persistencia y migraciones |
| PostgreSQL | Base de datos |
| OpenAPI / Scalar | Documentación de la API |
| xUnit | Pruebas automatizadas |

## Arquitectura

El backend utiliza una arquitectura de monolito modular basada en principios de Clean Architecture, priorizando la simplicidad, separación de responsabilidades y mantenibilidad.

```text
MiPos/
├── src/
│   ├── MiPos.Api
│   ├── MiPos.Application
│   ├── MiPos.Domain
│   └── MiPos.Infrastructure
├── tests/
│   ├── MiPos.UnitTests
│   └── MiPos.IntegrationTests
├── docs/
├── AGENTS.md
├── README.md
└── MiPos.slnx
```

| Proyecto | Responsabilidad |
|---|---|
| MiPos.Api | Controladores, configuración y exposición HTTP. |
| MiPos.Application | Servicios y lógica de aplicación. |
| MiPos.Domain | Entidades y conceptos del dominio. |
| MiPos.Infrastructure | Persistencia e integraciones externas. |

## Desarrollo local

### Requisitos

- .NET 10 SDK.
- PostgreSQL.
- Git.

### Restaurar dependencias

```bash
dotnet restore MiPos.slnx
```

### Configurar la base de datos

Crea una base de datos PostgreSQL y configura la cadena de conexión mediante User Secrets en desarrollo.


```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<connection-string>" --project src/MiPos.Api
```

Las credenciales y configuraciones sensibles no deben almacenarse en el repositorio.

### Configurar autenticación

Configura `Jwt:SigningKey` con 32 bytes aleatorios codificados en Base64, mediante
User Secrets en desarrollo o `Jwt__SigningKey` en la instalación. Usa una
clave distinta por instalación. Ajusta `Jwt:AccessTokenHours` si necesitas
cambiar la vigencia predeterminada de 12 horas. `Jwt:Issuer` y `Jwt:Audience`
configuran el emisor y la audiencia.

Antes de aplicar `UpdateUserProfileAndGlobalUsername` a una base existente,
revisa si hay usernames normalizados repetidos o correos pendientes:

```sql
SELECT normalized_username, count(*)
FROM users
GROUP BY normalized_username
HAVING count(*) > 1;

SELECT id, business_id, username
FROM users
WHERE email IS NULL OR email !~ '^[^@[:space:]]+@[^@[:space:]]+$';
```

Si alguna consulta devuelve filas, resuelve los conflictos y completa los
correos reales antes de migrar. La migración se detiene si quedan casos
pendientes. Conserva el nombre existente completo en `first_name` y deja
`last_name` vacío a nivel de base de datos para esos perfiles históricos.

Aplica las migraciones sobre la base que hayas configurado para la instalación:

```bash
dotnet ef database update --project src/MiPos.Infrastructure --startup-project src/MiPos.Api
```

La migración de modos de inventario y precio está pensada para una base de
desarrollo vacía. Configura la conexión a una base nueva antes de aplicar las
migraciones. Este cambio de esquema no traslada los datos de inventario existentes.

La migración de asignación de usuarios conserva los datos y asigna a cada
usuario operativo existente cuando su negocio tiene una sola sede activa.
Si hay usuarios de un negocio sin sede activa o con varias, la migración
se interrumpe y revierte. Para datos de prueba, puedes configurar una base
local nueva y aplicar las migraciones desde cero.

El login requiere un negocio, un rol y un usuario activos.
`POST /api/v1/businesses` recibe los datos del negocio, una lista `branches` con al menos una sede
y el objeto `administrator`. El servidor registra el negocio, sus sedes,
sus mesas iniciales y el administrador en una transacción. La respuesta incluye
`businessId`, `branchId` (primera sede), `branchIds` y `administratorId`. El username es único
en toda la base de datos. El usuario inicial recibe el rol `SUPERADMIN`
y su contraseña se guarda como hash.

Con la API disponible por HTTPS, envía `POST /api/v1/auth/login` con
`Content-Type: application/json` y el cuerpo
`{"username":"<usuario>","password":"<contraseña>"}`. Usa el token de
`data.accessToken` como `Authorization: Bearer <token>` para consultar, por
ejemplo, `GET /api/v1/typologies`.

### Compilar

```bash
dotnet build MiPos.slnx
```

### Ejecutar la API

```bash
dotnet run --project src/MiPos.Api --launch-profile https
```

En el entorno de desarrollo están disponibles:

- `/health` — Estado de la API.
- `/openapi/v1.json` — Especificación OpenAPI.
- `/scalar/v1` — Documentación interactiva.

### Sincronizar OpenAPI con Bruno

Cada desarrollador genera y mantiene su propia colección OpenCollection en
`bruno/`, en la raíz del repositorio. Git ignora toda la carpeta, incluidos
los entornos, scripts personalizados y `bruno/.bruno-openapi-sync/state.yml`.
Guarda las credenciales como secretos locales de Bruno.

Instala .NET 10, Node.js 22 o posterior y el sincronizador una vez. Comprueba que
`dotnet` y `bruno-openapi-sync` estén disponibles en el PATH de la terminal de Rider.

```bash
npm install --global @brpaz/bruno-openapi-sync@1.0.5
dotnet restore MiPos.slnx
```

Para generar la colección por primera vez, ejecuta **Build MiPos.Api Debug + Sync Bruno**
en Rider o `./scripts/sync-bruno.sh` desde la raíz del repositorio. Después, abre
la carpeta `bruno/` en Bruno como una colección OpenCollection y configura el
entorno local con la URL de tu API.

La configuración compartida de Rider compila `MiPos.Api` en Debug, genera OpenAPI
bajo `src/MiPos.Api/obj/bruno/` y sincroniza la colección local sin levantar la API.
La salida muestra el resumen de la sincronización. Si falla, el build continúa con
una advertencia. Las compilaciones ordinarias, Release, la publicación, CI y las
pruebas no sincronizan la colección.

También puedes ejecutar el flujo manualmente desde la raíz del repositorio:

```bash
./scripts/sync-bruno.sh --dry-run  # Previsualizar cambios en la colección local
./scripts/sync-bruno.sh            # Compilar, generar OpenAPI y sincronizar
./scripts/sync-bruno.sh --no-build # Sincronizar con la API ya compilada en Debug
```

Conserva el archivo local `state.yml` para que el sincronizador pueda vincular
las solicitudes con sus `operationId` entre ejecuciones. El script sincroniza
sin `--overwrite` y conserva los scripts, entornos, variables y demás
personalizaciones que admite el sincronizador. Estos cambios locales no se
comparten mediante Git.

### Ejecutar pruebas

```bash
dotnet test MiPos.slnx
```

Para ejecutar las pruebas con PostgreSQL, define
`MIPOS_IDENTITY_TEST_CONNECTION`, `MIPOS_ROLES_TEST_CONNECTION`,
`MIPOS_ORGANIZATION_TEST_CONNECTION`, `MIPOS_USERS_TEST_CONNECTION`,
`MIPOS_CATEGORIES_TEST_CONNECTION` y `MIPOS_PRODUCTS_TEST_CONNECTION` con bases
temporales vacías y distintas, con nombres que comiencen por `mipos_test_`.

## Documentación

- [Arquitectura](docs/architecture.md)
- [Reglas de negocio](docs/business-rules.md)
- [Convenciones de la API](docs/api-conventions.md)
- [Modelo de base de datos](docs/database.dbml)
- [Instrucciones para agentes de IA](AGENTS.md)

## Flujo de desarrollo

- `main`: versiones estables.
- `develop`: integración de funcionalidades.
- `feature/*`: desarrollo de funcionalidades individuales.

Los cambios se integran mediante Pull Requests y los commits siguen la convención Conventional Commits.

## Estado del proyecto

Actualmente en desarrollo del MVP. Las funcionalidades se implementan progresivamente.

---

**MiPos — Proyecto privado.**

## Logs operativos

La clave `OperationalLogs:Enabled` se lee al arrancar la API. Los logs
operativos están habilitados en `Development` y deshabilitados en
`Production`, el ambiente que usa el Dockerfile para Render.
`OperationalLogs__Enabled` permite sobrescribir el valor por instalación.
Con los logs deshabilitados, el endpoint de telemetría responde `404` a
envíos autenticados y los errores inesperados se registran en consola.

En Render configura `ConnectionStrings__DefaultConnection` y
`Jwt__SigningKey` en **Environment**. En desarrollo, usa User Secrets
para esos valores.

En desarrollo, la API escribe archivos JSON Lines diarios en `logs/` en la
raíz del repositorio. Git ignora esa carpeta. En una instalación, la ruta
predeterminada es `%ProgramData%\MiPos\Logs` en
Windows y en la carpeta de datos locales del proceso en otros sistemas. La
configuración `OperationalLogs:Directory` permite cambiar la ubicación.
La cuenta que ejecuta la API necesita permisos de escritura y eliminación en
esa carpeta. Limita la lectura a personal de soporte autorizado.

Los registros de cada usuario están en `users/<userId>/<fecha>.jsonl`.
Los registros sin usuario autenticado están en `system/<fecha>.jsonl`.
La API rota los archivos a los 20 MiB y aplica una retención de 14 días con
un presupuesto total de 1 GiB durante la limpieza periódica.

El endpoint autenticado `POST /api/v1/telemetry/events` recibe `AppEvent` y
`AppError`. Envía `category` y `deviceDateTime` en UTC, junto con
`appEvent` para un evento o `message` o `exception` para un error.
`stackTrace` y `relatedTraceId` son opcionales. Envía mensajes y trazas ya
depurados de credenciales y datos personales. El estado `204` confirma
la recepción en la cola local. El registro en disco es asíncrono.

Usa `AppError` para fallos que detecta Flutter, como un timeout antes de
recibir respuesta. Los estados HTTP devueltos por la API ya se registran
como `ApiRequest`. Ejemplo de un error detectado en Flutter:

```json
{
  "category": "AppError",
  "appEvent": "checkout.payment_confirmation",
  "exception": "TimeoutException",
  "message": "Se agotó el tiempo de espera.",
  "deviceDateTime": "2026-12-12T15:11:12.123Z"
}
```

Flutter puede enviar `X-Device-DateTime` en cada petición con la hora del
dispositivo en ISO 8601, por ejemplo `2026-12-12T15:11:12.123Z`. La API
guarda el valor en UTC como `deviceDateTime` del `ApiRequest`. Si el
encabezado falta o es inválido, el campo queda en `null`.

La API devuelve el identificador de la solicitud en `X-Trace-Id`.
Soporte puede buscar ese valor en los archivos para relacionar solicitudes
y excepciones. El campo `response` guarda una copia del JSON de hasta 64 KiB, con
campos sensibles ocultos. El cuerpo de autenticación, las respuestas sin
JSON y las que exceden ese tamaño quedan como `null`.
