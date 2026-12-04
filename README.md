# Biblioteca Multimedia

Proyecto final de Programación Web III. Web para organizar películas, series,
anime y videojuegos, con catálogo compartido y biblioteca personal privada.

- **Integrante:** Mauricio Rivero Mendez.
- **GitHub:** [MRM123-byte](https://github.com/MRM123-byte).
- **Repositorio:** [BibliotecaMultimedia](https://github.com/MRM123-byte/BibliotecaMultimedia).
- **Plataforma:** .NET 10, ASP.NET Core MVC + Web API, EF Core 10.0.15 y SQL Server.
- **SDK utilizado:** 10.0.400. Swagger: Swashbuckle.AspNetCore 10.2.3.

## Funciones

Registro, ingreso y cierre de sesión; búsqueda y categorías del catálogo; ficha
con sinopsis, imagen, fecha y géneros; biblioteca con estados, puntuación y
reseña privada con publicación opcional; pendientes y retirada de obras. La biblioteca se filtra por
título, categoría, estado y género, y se ordena por fecha, título o puntuación.
La interfaz se adapta a escritorio y móvil. Swagger permite probar la API.

Al añadir una obra se elige su estado inicial (Pendiente por defecto). En la ficha,
el navegador pide confirmación si se intenta salir con cambios sin guardar en
estado, nota, opinión o visibilidad. Guardar o devolver todos los campos a su
valor original elimina el aviso. Es una protección del navegador, no autoguardado;
no garantiza recuperación si se cierra el proceso o el sistema.

El registro web exige confirmar la contraseña, con comprobación en cliente y
servidor. Ambos campos tienen control de visibilidad. El contrato de registro de
Identity en Swagger conserva email y password; la confirmación es parte del formulario web.

El catálogo local funciona sin claves externas. Los adaptadores TMDB/RAWG
permiten buscar e importar fichas individuales cuando se configuran credenciales.
La conexión real con ambos proveedores se verificó el 4 de diciembre de 2026.
Las fichas de prueba son ficticias y se identifican en su descripción. Las fichas
importadas de los proveedores se distinguen por su referencia externa.
No incluye reproducción, seguimiento por episodio, seguidores, mensajería ni Android.

### Opiniones privadas y públicas

Las opiniones aparecen en las tarjetas de «Mi biblioteca». Al guardar cambios
se vuelve a esa pantalla con confirmación; el orden predeterminado muestra primero
las entradas modificadas más recientemente. La ficha permite editar el texto y marcar
«Publicar mi opinión y puntuación». Sin marcar, ambos datos siguen privados.

Las opiniones publicadas aparecen en «Opiniones de la comunidad», incluso sin
sesión, con texto, puntuación opcional y fecha. El autor muestra su nickname, o
«Lector de la comunidad» mientras no haya elegido uno: no se expone su correo,
identificador, estado ni biblioteca. Desmarcar
la opción retira la publicación. Vaciar la reseña desactiva la publicación; retirar
la entrada elimina también su opinión. No se publican puntuaciones aisladas.

La migración `ResenasPublicasOpcionales` añade `ResenaPublica` con valor inicial
false: ninguna reseña anterior se publica automáticamente. En otra PC o una copia
existente, aplicar `dotnet ef database update --project BibliotecaMultimedia.Api.csproj`
antes de iniciar la versión nueva.

Swagger: PUT `/api/biblioteca/{id}` acepta `resenaPublica` (false por defecto).
GET `/api/contenidos/{id}/resenas?pagina=1&tamano=10` permite consultar opiniones
públicas paginadas sin autenticación. Los endpoints de biblioteca mantienen su
autorización y solo el propietario puede modificar o retirar su entrada. Se
verificaron 21 comprobaciones con dos cuentas y lectura anónima, incluyendo
privacidad, publicación, retirada, CSRF y codificación de texto HTML.

### Perfil, favoritas y navegación

Pulsar el correo de la cabecera abre `/mi-perfil`. Al elegir un nickname, la
cabecera lo muestra en lugar del correo. El nickname es único sin distinguir
mayúsculas, admite de 3 a 30 letras sin tildes, números y guion bajo. Cambiarlo
actualiza también la firma de las opiniones públicas anteriores. Hay seis
avatares incorporados; no se suben archivos ni se admiten URLs externas.

El perfil es privado: muestra estadísticas por estado y tipo, favoritas y todas
las opiniones propias, indicando cuáles son públicas. Anime se cuenta separado
de películas y series. Favoritas y opiniones tienen páginas de ocho entradas.
Marcar una favorita desde la biblioteca o ficha no modifica su nota ni publica
la entrada. Retirar una obra de la biblioteca elimina también su marca favorita.

El menú de categorías se abre con el botón ☰. Películas, series, anime y
videojuegos despliegan accesos a populares, catálogo guardado y búsqueda por
tipo. Funciona en móvil y con teclado; Escape lo cierra y devuelve el foco.

La migración `PerfilYFavoritas` agrega nickname, avatar y favorita, con índice
único para el nickname normalizado. Conserva los datos existentes: nickname
vacío, avatar estrella y favorita false. Aplicar `dotnet ef database update`
antes de iniciar esta versión, también al actualizar otra PC.

Swagger incluye GET y PUT `/api/perfil`, y PUT
`/api/biblioteca/{id}/favorita` con cuerpo `{"favorita": true}`. Requieren token
Bearer; el usuario se obtiene de la sesión autenticada, nunca de un ID enviado.
Los formularios web requieren antifalsificación. Un nickname duplicado devuelve
409 en la API; datos inválidos 400, acceso anónimo 401 y entrada ajena 404.

Validación de esta entrega: compilación sin advertencias, migración aplicada y
sin cambios pendientes; 78 comprobaciones de API/interfaz con dos cuentas,
incluidos aislamiento, validación, paginación, nickname público, favoritas y
menú móvil. Una prueba adicional confirmó GET 200 y los mismos datos del perfil
y favorita después de detener y reiniciar la aplicación con SQL Server.

## Instalación en otra PC

Instalar **SDK .NET 10** y el motor **SQL Server Developer o Express**. SSMS es
opcional y no reemplaza al motor. NuGet necesita Internet para restaurar paquetes.

```powershell
git clone https://github.com/MRM123-byte/BibliotecaMultimedia.git
cd BibliotecaMultimedia
dotnet restore BibliotecaMultimedia.Api.csproj
dotnet tool restore
dotnet build BibliotecaMultimedia.Api.csproj
```

También se puede extraer el ZIP y abrir su única carpeta principal. El `.csproj`
y `Program.cs` están en la raíz. Los comandos indican el proyecto explícitamente
para evitar ambigüedad con la solución `.slnx`.

### 1. Conectar SQL Server

`appsettings.json` contiene este ejemplo sin credenciales reales:

```text
Server=localhost;Database=BibliotecaMultimediaDb;Trusted_Connection=True;TrustServerCertificate=True
```

Usa autenticación de Windows. Para Express, la instancia suele ser
`localhost\SQLEXPRESS`; para LocalDB, `(localdb)\MSSQLLocalDB`. Comprobar el nombre
real en SSMS. Dentro de JSON, duplicar la barra: `\\`. Se puede cambiar la
conexión solo en la terminal actual sin modificar archivos:

```powershell
$env:ConnectionStrings__Biblioteca='Server=localhost\SQLEXPRESS;Database=BibliotecaMultimediaDb;Trusted_Connection=True;TrustServerCertificate=True'
```

En Linux/macOS se requiere SQL Server accesible y otra forma de autenticación;
la conexión Windows no funciona sin ajustes. El proyecto no contiene una base `.bak`.

### 2. Aplicar migraciones

La cuenta de instalación necesita permiso para crear/modificar la base local.

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet ef database update --project BibliotecaMultimedia.Api.csproj
```

La migración crea tablas de negocio e Identity, claves, índices únicos y
restricciones. La aplicación no modifica automáticamente el esquema al iniciar.
Para comprobar que el modelo coincide con la migración:

```powershell
dotnet ef migrations has-pending-model-changes --project BibliotecaMultimedia.Api.csproj
```

### 3. Cargar la demostración

Elegir una contraseña temporal de al menos 8 caracteres con mayúscula,
minúscula, número y símbolo. No usar una contraseña personal ni guardarla en Git.

```powershell
$env:Seed__Password=Read-Host 'Contraseña temporal para las cuentas de prueba'
dotnet run --project BibliotecaMultimedia.Api.csproj --no-launch-profile -- --seed
Remove-Item Env:Seed__Password
```

Crea `catalogador@example.test` y `lector@example.test` con la contraseña indicada,
tres géneros y ocho fichas ficticias. Catalogador puede editar el catálogo;
lector sirve para comprobar restricciones. La carga es idempotente: no reemplaza
cuentas, contraseñas ni fichas existentes. Si las cuentas ya existían, conservan
su contraseña anterior. Solo se permite en Development. El registro normal
crea lectores y nunca concede el rol Catalogador.

### 4. Abrir web y Swagger

```powershell
dotnet dev-certs https --trust
dotnet run --project BibliotecaMultimedia.Api.csproj --launch-profile https
```

- Web: <https://localhost:7183/>
- Swagger: <https://localhost:7183/swagger>

Para pruebas locales se puede usar `--launch-profile http`: web en
<http://localhost:5189/> y Swagger en <http://localhost:5189/swagger>.
Detener con Ctrl+C. Se usa localhost en cada equipo; no hace falta publicar una web.

Si el puerto está ocupado, detener la otra ejecución o elegir uno diferente con
`--no-launch-profile -- --urls http://localhost:5191`, manteniendo el entorno
Development. Swagger solo se habilita en ese entorno.

## Conectar TMDB y RAWG

La portada muestra tendencias semanales de películas y series de TMDB, y juegos
de los últimos 12 meses ordenados por incorporaciones a bibliotecas de RAWG.
No representa un ranking de jugadores activos. «Catálogo guardado» permite
consultar las fichas que ya están en SQL Server, incluidas las de demostración.

El buscador de portada y el de resultados ofrecen Todo, Películas, Series, Anime
y Videojuegos. Conservan título y selección al buscar e iniciar sesión. La categoría
que se está explorando preselecciona el filtro en portada. Anime consulta películas
y series, aplicando la clasificación aproximada descrita más abajo; no es un tipo
independiente en TMDB. Se verificaron los cinco filtros con Naruto y la vista móvil.

La búsqueda principal consulta películas, series y videojuegos en los proveedores,
aunque la obra no esté guardada. Requiere ingresar y muestra hasta 20 resultados
por tipo y página; Anterior/Siguiente conservan título y filtro. Cambiar la búsqueda
reinicia la página. Anime se busca entre
películas y series. «Guardar y ver ficha» importa la selección; después se añade
a la biblioteca personal. Navegar por populares no llena automáticamente la base.
La cobertura depende de TMDB/RAWG: una obra ausente de ambos no aparecerá.

En `appsettings.json`, `Descubrimiento:CacheMinutos` controla la caché de destacados
(15 minutos por defecto; rango 1–60) y `Descubrimiento:JuegosMeses` su ventana de
lanzamientos (12 meses; rango 1–24). Se actualiza al consultar tras vencer la caché.
Si falla un proveedor, se muestra un aviso y sigue disponible el catálogo local.
La búsqueda «Todos» pertenece a la web; en Swagger se consulta cada recurso por separado.
GET `/api/proveedores/buscar` acepta `pagina` entre 1 y 500; conserva su respuesta
de lista e informa `X-Pagina` y `X-Hay-Mas` en las cabeceras. La web consulta la misma
página de cada tipo y permite avanzar si cualquiera tiene más resultados. Cada
página se guarda por separado en caché. No se siguen URLs devueltas en `next`:
el backend construye siempre la solicitud al host fijo del proveedor.

Las consultas salen del backend, sin enviar claves al navegador. Obtener acceso
desde [TMDB](https://developer.themoviedb.org/docs/getting-started) y
[RAWG](https://rawg.io/apidocs), aceptando sus condiciones con la cuenta propia.
En TMDB se usa **API Read Access Token**, no la clave v3. Guardar fuera de Git:

```powershell
dotnet user-secrets set 'Proveedores:TmdbToken' 'REEMPLAZAR_POR_TOKEN_LOCAL' --project BibliotecaMultimedia.Api.csproj
dotnet user-secrets set 'Proveedores:RawgKey' 'REEMPLAZAR_POR_CLAVE_LOCAL' --project BibliotecaMultimedia.Api.csproj
```

Los valores del ejemplo no son credenciales. User Secrets se carga en Development;
no es una bóveda cifrada. Alternativa: variables `Proveedores__TmdbToken` y
`Proveedores__RawgKey`. No compartir comandos/salidas que contengan claves.
Reiniciar la aplicación después de configurarlas.

Ingresar y abrir «Buscar en TMDB y RAWG», buscar un título, guardar la ficha y
añadirla a la biblioteca. En Swagger: GET `/api/proveedores/buscar` y POST
`/api/proveedores/importar`. La importación devuelve 200 con el ID local y
reutiliza la ficha si ya existía. Cualquier lector registrado puede importar
metadatos del proveedor; solo Catalogador puede editarlos manualmente.

TMDB diferencia `movie` y `tv`; RAWG usa `game`. Anime es una clasificación de
película o serie. Se marca como probable anime la animación con idioma original
japonés; el resto queda sin confirmar. El filtro es aproximado, se aplica a los
resultados de cada página y puede omitir obras. Una página filtrada vacía puede
tener páginas posteriores disponibles. Catalogador puede corregir esAnime
mediante PUT. No se añadió una tercera API.

Se conserva una ficha mínima: título, sinopsis, URL de imagen, fecha, géneros e
identidad externa. No se descargan catálogos completos. Las búsquedas se guardan
en memoria tres minutos, se limita la frecuencia y cada consulta espera hasta
ocho segundos. Un fallo externo no impide usar lo ya guardado. No hay
sincronización automática. Además de las pruebas con HTTP simulado y SQL real,
el 4 de diciembre se verificaron búsquedas e importaciones reales de Interstellar,
Breaking Bad, Naruto y Minecraft. Las cuatro fichas conservaron imágenes,
sinopsis, géneros e identidad externa; repetir la importación no creó duplicados
y persistieron después de reiniciar.

Se incluye el logo oficial y aviso de TMDB en «Acerca», y enlaces RAWG en las
páginas. Uso académico no comercial. Antes de publicar o ampliar el servicio,
revisar condiciones, retención y atribución vigentes; no se afirma permiso de
almacenamiento indefinido de metadatos.

## Recuperación y visibilidad de contraseña

El ojo permite mostrar y ocultar la contraseña en ingreso, registro y
restablecimiento. No consulta ni recupera la contraseña almacenada: solo cambia
la visibilidad del texto que se está escribiendo.

«Olvidé mi contraseña» abre `/cuenta/recuperar`. El envío SMTP queda pendiente
de configuración; mientras falte, la pantalla informa que no está disponible
(HTTP 503). No se muestran enlaces de recuperación en pantalla ni en los logs.
Configurar estos valores con User Secrets, usando datos propios:

```powershell
dotnet user-secrets set 'Correo:Host' 'smtp.proveedor.example' --project BibliotecaMultimedia.Api.csproj
dotnet user-secrets set 'Correo:Puerto' '587' --project BibliotecaMultimedia.Api.csproj
dotnet user-secrets set 'Correo:Remitente' 'cuenta@proveedor.example' --project BibliotecaMultimedia.Api.csproj
dotnet user-secrets set 'Correo:Usuario' 'cuenta@proveedor.example' --project BibliotecaMultimedia.Api.csproj
dotnet user-secrets set 'Correo:Password' 'REEMPLAZAR_POR_CREDENCIAL_SMTP_LOCAL' --project BibliotecaMultimedia.Api.csproj
dotnet user-secrets set 'Correo:UrlPublica' 'https://localhost:7183' --project BibliotecaMultimedia.Api.csproj
```

El servidor debe admitir autenticación por credenciales y STARTTLS (normalmente
puerto 587); no admite TLS implícito del puerto 465. Algunos proveedores requieren
una contraseña de aplicación. Las variables `Correo__Host`, `Correo__Puerto`,
`Correo__Remitente`, `Correo__Usuario`, `Correo__Password` y `Correo__UrlPublica`
son alternativas. No incluir credenciales reales en appsettings, Git o el ZIP.

`UrlPublica` es el origen HTTPS fijo, sin ruta, consulta ni fragmento, para evitar
construir enlaces con una cabecera Host manipulada. En local, abrir el correo y
el enlace en la misma PC que ejecuta la aplicación: localhost en el teléfono
apuntaría al teléfono. Reiniciar después de configurar.

Identity genera el token y valida el cambio; dura 30 minutos y deja de ser válido
después de usarlo. No se exige correo confirmado en este flujo web, ya que las
cuentas actuales no lo confirman. Se responde con el mismo mensaje para correos
existentes e inexistentes, se limita el reenvío por correo a dos minutos en memoria
y se aplica CSRF y el límite de acceso por IP. No se revela la contraseña anterior.
La sesión del navegador que completa el cambio se cierra; otras cookies se
revalidan con el intervalo de Identity. Los tokens API ya emitidos pueden seguir
vigentes hasta su vencimiento (15 minutos).

Se verificaron 25 comprobaciones de interfaz y dominio con Identity y SQL Server,
incluidos tokens inválidos, usados y caducados, CSRF y contraseña anterior
rechazada. El transporte de correo se simuló, sin mensajes externos. Para verificar
SMTP cuando se configure: registrar una cuenta con correo propio, solicitar el
enlace, recibirlo, cambiar la contraseña, ingresar con la nueva y comprobar que
el enlace usado no permite otro cambio. No capturar el token ni la contraseña.
Este flujo web no modifica los endpoints auxiliares de correo de Identity API.

## API y recorrido de evaluación

### Fichas ampliadas y géneros

La ficha sigue este orden: datos principales; sinopsis y tráiler; biblioteca personal;
reparto/equipo; galería; opiniones; obras relacionadas. Los datos ausentes
se identifican como no disponibles. La información ampliada se consulta al proveedor
y se conserva en memoria durante 30 minutos (un minuto si hubo fallos); no modifica
las tablas ni requiere otra migración. SQL Server mantiene la ficha mínima y los
datos personales. El catálogo y la sinopsis guardados siguen disponibles sin conexión
al proveedor. Los géneros también recurren a las fichas locales si falla la consulta.

TMDB proporciona duración o temporadas/episodios, estado de producción, valoración,
clasificación por edad, compañías, dirección, guion, reparto, tráiler y galería.
Se muestran hasta ocho personas, seis imágenes y ocho obras relacionadas. En series
se consultan los créditos de la última temporada, indicándolo en pantalla. En anime,
las voces son las registradas por TMDB: no se garantiza cobertura de doblajes. Las
compañías se presentan como productoras, sin atribuirles automáticamente la animación.
La certificación se busca primero en Bolivia, luego España, Estados Unidos y otros
países disponibles, siempre mostrando el código del país y sin convertir edades.
La valoración externa se distingue de la puntuación personal.

El tráiler de TMDB abre YouTube en otra pestaña; se prefieren los marcados oficiales
y, dentro de esa prioridad, español. Solo se aceptan identificadores de vídeo válidos.
Las imágenes abren una versión ampliada en otra pestaña. No se descarga ni reproduce
la obra completa. Las imágenes de TMDB y RAWG se restringen a sus CDN conocidos.

RAWG usa únicamente detalle, capturas y listado por género: desarrolladora, editora,
plataformas, ESRB, valoración y Metacritic cuando existen. No se invocan sus rutas
de vídeos, tiendas ni recomendaciones de pago. «Más de este género» consulta juegos
con el primer género informado, ordenados por incorporaciones a bibliotecas. No es
una recomendación personalizada. TMDB utiliza recomendaciones, y recurre al género
cuando no hay resultados; la obra actual se excluye en ambos casos.

Pulsar un género abre `/genero/{id}?recurso=movie|tv|game&pagina=1`. El ID de la ruta
es local y se resuelve a su código externo guardado. Se conserva el tipo de la ficha
de origen: Drama de una película lista películas; el de una serie lista series.
Los géneros de ambos proveedores no se mezclan automáticamente. Los resultados se
paginan y las fichas externas se importan solo al elegir «Guardar y ver ficha».

Swagger incluye GET `/api/contenidos/{id}/ficha`, público y con límite de solicitudes.
Devuelve los datos ampliados y avisos por fallos parciales; 404 si la obra local no
existe. Las credenciales no se envían al navegador. La página de detalle y la de
géneros también tienen el límite de proveedores. Las rutas externas se construyen
con recursos e identificadores validados, sin aceptar destinos arbitrarios.

Validación: 26 comprobaciones con películas, series, anime y juegos reales; 16 de
datos incompletos, URLs, caché y errores simulados; y 3 sin credenciales, comprobando
la continuidad de la ficha y el catálogo local. Las pruebas no alteran las bibliotecas
de los usuarios existentes. RAWG gratuito conserva sus límites de uso y atribución.

La web usa cookie HttpOnly y protección antifalsificación. La API usa Bearer;
una cookie web no autoriza el acceso a sus datos privados.

En Swagger, ejecutar POST `/api/auth/login` con email y contraseña, dejando
useCookies=false y useSessionCookies=false. Copiar accessToken en **Authorize**,
sin escribir Bearer delante. Dura 15 minutos. POST `/api/auth/refresh` permite
renovarlo con refreshToken, válido un día. Cerrar sesión web elimina la cookie,
pero no revoca un token API emitido. No mostrar tokens en capturas.

| Prueba | Operación | HTTP esperado |
| --- | --- | --- |
| Catálogo público | GET /api/contenidos | 200 |
| Crear como Catalogador | POST /api/contenidos | 201 y Location |
| Consultar/editar ficha | GET y PUT /api/contenidos/{id} | 200 y 204 |
| Consultar relaciones | GET /api/contenidos/{id}/generos y /referencias | 200 |
| Biblioteca propia | POST /api/biblioteca, GET y PUT /api/biblioteca/{id} | 201, 200 y 204 |
| Nota 11, género inválido o duplicado | POST/PUT correspondiente | 400 |
| ID inexistente | GET /api/contenidos/2147483647 | 404 |
| Sin token | GET /api/biblioteca | 401 |
| Lector edita catálogo | POST /api/contenidos | 403 |
| Entrada ajena | GET/PUT/DELETE /api/biblioteca/{id} con otra cuenta | 404 |
| Persistencia | Reiniciar y GET del ID creado | 200, mismos datos |
| Retirar y borrar | DELETE de entrada; luego DELETE de contenido | 204 y 204 |

Ejemplo POST/PUT de contenido. Adaptar generoIds con GET /api/generos; cada
nueva obra necesita una referencia externa diferente:

```json
{
  "titulo": "Película de demostración",
  "tipoContenido": "Pelicula",
  "esAnime": false,
  "descripcion": "Ficha ficticia para la evaluación.",
  "imagenUrl": null,
  "fechaLanzamiento": "2026-01-10",
  "generoIds": [1],
  "referencia": { "proveedor": "TMDB", "tipoRecurso": "movie", "idExterno": "demo-evaluacion-001" }
}
```

POST biblioteca: `{"contenidoId":1,"estado":"Completado"}`. Si se omite estado,
se usa Pendiente; valores fuera del enum devuelven 400. PUT biblioteca:

```json
{"estado":"EnCurso","puntuacion":8,"resena":"Reseña privada de prueba.","resenaPublica":false}
```

Estados: Pendiente, EnCurso, Completado, EnPausa, Abandonado. Nota opcional de 1
a 10; null significa sin nota. Una reseña vacía o null se elimina. PUT reemplaza
los campos editables. No hace falta completar una obra para puntuarla.
`GET /api/biblioteca?estado=Pendiente` es la watchlist.

Para probar persistencia, conservar el ID del POST, consultar, detener con
Ctrl+C, iniciar de nuevo y repetir GET. No borrar la ficha antes de esa prueba.

## Modelo y organización

| Entidad del diagrama | Acceso mediante Swagger |
| --- | --- |
| Usuario | Registro, autenticación y GET /api/usuarios/me |
| Contenido | CRUD /api/contenidos |
| EntradaBiblioteca | CRUD privado /api/biblioteca, estado, nota y reseña |
| Género | CRUD /api/generos |
| ContenidoGénero | Asignación con generoIds y consulta desde la ficha |
| ReferenciaExterna | Asignación con referencia, consulta e importación |

Las seis entidades y sus relaciones están representadas; no se crea un CRUD
independiente para cada tabla intermedia. Esta correspondencia permite revisar
la cobertura solicitada del 70% sobre el modelo.

- Models: entidades y modelos de pantalla.
- DTOs: contratos de entrada/salida.
- Data: contexto, migración y carga de prueba.
- Controllers: rutas web/API, autorización y validación.
- Services: operaciones compartidas de biblioteca y adaptadores externos.
- Views y wwwroot: Razor, estilos, JavaScript y logo de atribución.
- Infrastructure: manejo común de errores.

Índices únicos garantizan una entrada por usuario/obra y una identidad por
proveedor/tipo/ID. El título no es identificador. Estado, nota y reseña pertenecen
a EntradaBiblioteca. Retirarla no borra la ficha compartida. Las fichas y géneros
en uso no pueden eliminarse.

## Seguridad y límites

Se verificaron permisos por rol, aislamiento entre cuentas, CSRF, codificación
HTML, redirecciones locales y validación. EF utiliza consultas parametrizadas.
El backend no acepta URLs arbitrarias para proveedores y no registra las URLs
que contienen la clave RAWG. El catálogo es público por diseño.

Se aplican CSP, protección contra frames y cookies HttpOnly con duración de dos
horas. Cuerpos de hasta 64 KiB; 240 solicitudes/minuto/IP y límites de 20 para
acceso y proveedores. Exceso: 429 con Retry-After. Son límites en memoria por
instancia, no protección contra ataques distribuidos. Identity bloquea
 temporalmente después de cinco contraseñas incorrectas.

La conexión Windows evita una contraseña SQL publicada, pero **no reduce los
permisos de la cuenta Windows**. Para datos reales, usar una cuenta dedicada sin
sysadmin/db_owner, con lectura/escritura solo sobre esta base. Aplicar migraciones
con otra cuenta con permisos de esquema. La ejecución normal no necesita DDL
ni acceso a otras bases. No se cambiaron usuarios SQL ni el firewall del equipo.
Mantener el motor local y no abrir su puerto a Internet.

En esta PC se observó autenticación Windows exclusiva y conexión por memoria
compartida; la cuenta actual tiene sysadmin. Es una limitación del entorno de
desarrollo, no mínimo privilegio verificado. Un administrador de la PC/SQL puede
leer la base independientemente de los permisos de la web.

TrustServerCertificate=True es solo para desarrollo local. Para SQL remoto usar
TLS con certificado válido y Encrypt=True;TrustServerCertificate=False. Fuera de
Development se habilitan HTTPS/HSTS y cookie Secure. AllowedHosts admite solo
nombres locales. No se empaquetan claves, bases ni certificados privados.

El registro no confirma correo. Las rutas auxiliares de Identity para correo y
2FA no forman parte de la demostración. La recuperación web tiene un adaptador
SMTP preparado, pendiente de configurar y verificar con correo real.
Antes de una publicación abierta hay que completar ese flujo, separar permisos
SQL y revisar recuperación, secretos y retención. Las pruebas y la revisión
estática reducen riesgos; no certifican ausencia total de vulnerabilidades.

## Evidencias, defensa y ZIP

`docs/Evidencias.pdf` se entrega **fuera del ZIP**. Incluye capturas reales,
códigos HTTP y persistencia, y distingue pruebas locales de proveedores
simulados. Las herramientas auxiliares de pruebas/PDF quedan fuera del proyecto.

Los commits conservan etapas y están asociados a Mauricio Rivero Mendez. El
estudiante debe revisar y poder explicar el trabajo realizado con asistencia.
Para defenderlo: mostrar la web, DTO/controladores, filtro por UsuarioId en el
servicio, y finalmente índices/restricciones de la migración. Web y API comparten
las operaciones de biblioteca.

Generar el ZIP del último commit desde la raíz:

```powershell
git archive --format=zip --prefix=BibliotecaMultimedia/ --output=BibliotecaMultimedia-entrega.zip HEAD BibliotecaMultimedia.Api.csproj BibliotecaMultimedia.slnx global.json dotnet-tools.json Program.cs appsettings.json appsettings.Development.json Controllers DTOs Data Models Infrastructure Properties Services Views wwwroot
```

Contiene solo el proyecto y migraciones. README y PDF quedan aparte en GitHub.
No incluye bin, obj, .vs, .git ni temporales. El historial se revisa en el
repositorio público.

## Referencias oficiales

- [Antifalsificación ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0)
- [Vigencia de tokens Identity](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.identity.dataprotectiontokenprovideroptions.tokenlifespan?view=aspnetcore-10.0)
- [STARTTLS en SmtpClient](https://learn.microsoft.com/dotnet/api/system.net.mail.smtpclient.enablessl?view=net-10.0)
- [Limitación de solicitudes](https://learn.microsoft.com/aspnet/core/performance/rate-limit?view=aspnetcore-10.0)
- [Migraciones EF Core](https://learn.microsoft.com/ef/core/managing-schemas/migrations/)
- [Autenticación TMDB](https://developer.themoviedb.org/docs/authentication-application)
- [Búsqueda de películas](https://developer.themoviedb.org/reference/search-movie)
- [Búsqueda de series](https://developer.themoviedb.org/reference/search-tv)
- [Tendencias de películas](https://developer.themoviedb.org/reference/trending-movies)
- [Tendencias de series](https://developer.themoviedb.org/reference/trending-tv)
- [Consultas ampliadas TMDB](https://developer.themoviedb.org/docs/append-to-response)
- [Créditos de la última temporada](https://developer.themoviedb.org/reference/tv-series-credits)
- [Clasificaciones de películas](https://developer.themoviedb.org/reference/movie-release-dates)
- [Vídeos de películas](https://developer.themoviedb.org/reference/movie-videos)
- [Filtros de descubrimiento](https://developer.themoviedb.org/reference/discover-tv)
- [Esquema oficial RAWG: fechas y ordenación](https://api.rawg.io/docs/?format=openapi)
- [Condiciones y atribución TMDB](https://developer.themoviedb.org/docs/faq)
- [Acceso, límites y atribución RAWG](https://rawg.io/apidocs)
