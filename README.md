# Prueba técnica Senior .NET – JobBoard

## De qué se trata

JobBoard es un portal de empleo hecho en ASP.NET MVC 5 con .NET Framework 4.7.2, EF6, Autofac y AutoMapper. Tiene dos partes:

- **Candidato:** ve el listado de ofertas, lo filtra y se postula.
- **Reclutador:** crea, edita, activa o inactiva y elimina ofertas.

Imagine que el portal ya está en producción y que usted llega al equipo como desarrollador senior. Hay errores reportados por usuarios, cosas que quedaron a medias y código que se puede mejorar. Su trabajo es arreglar lo que falla, terminar lo que falta y dejar el código mejor de lo que lo recibió.

Nos interesa más cómo trabaja que la cantidad de cosas que alcance a hacer. En concreto, vamos a mirar:

- Si encuentra la causa real de cada error y no solo tapa el síntoma.
- Cómo diseña las soluciones y por qué elige una opción y no otra.
- Si el código queda probado, seguro, fácil de leer y con buen manejo de errores.
- Qué prioriza cuando no le alcanza el tiempo.
- Qué tan bien explica lo que hizo, por escrito y en persona.

## Qué necesita para correrlo

- Visual Studio 2019 o 2022 con soporte para .NET Framework 4.7.2.
- SQL Server (LocalDB, Express o Developer) y SSMS.
- Correr `scripts.sql`. Crea la base `elempleo`, la tabla `JobOffers` y algunas ofertas de ejemplo. Se puede correr varias veces sin problema.
- Tener activada la restauración de paquetes NuGet.
- Chrome o Edge.

La cadena de conexión `AppDbConnection` está en `JobBoard.Web/Web.config`. Si su servidor de SQL no es `localhost`, cámbiela y anote el cambio.

## Tiempo y reglas

Calcule unas **6 horas de trabajo**. Tiene 7 días calendario para entregar. Puede repartir las horas como le quede mejor; no esperamos que trabaje todos los días. Hay más trabajo del que cabe en ese tiempo, y eso es intencional: queremos ver qué decide hacer primero. En DECISIONS.md, anote cuánto tiempo le dedicó a cada parte, aproximadamente.

- **Obligatorio:** toda la Parte 1, las funcionalidades F1 y F2, y pruebas automáticas de lo que entregue.
- **Opcional:** el resto de la Parte 2 y la Parte 3. Escoja lo que le parezca más útil y cuéntenos por qué.
- **Siempre:** la Parte 4 (preguntas) y el archivo `DECISIONS.md`.

Tenga en cuenta:

1. Trabaje en un repositorio git a partir del código que le enviamos. Haga commits pequeños y que el mensaje diga por qué hizo el cambio.
2. No cambie de tecnología: siga con .NET Framework 4.7.2, MVC 5 y EF6. Puede agregar paquetes NuGet si explica para qué.
3. Puede usar herramientas de IA. Solo cuéntenos en `DECISIONS.md` para qué las usó. En la reunión de cierre tendrá que explicar todo el código que entregue.
4. Si algo no está claro en este documento, tome la decisión que le parezca razonable y anótela.

## Parte 1: errores reportados

Estos reportes llegaron de usuarios y del equipo de QA. Cada uno cuenta lo que la persona vio, no por qué pasa. Para cada uno: encuentre la causa, corríjala y escríbala en una línea en `DECISIONS.md`.

| ID | Quién lo reportó | Qué vio |
| --- | --- | --- |
| I1 | Reclutador | En "Ofertas publicadas" todas salen como Inactiva, aunque en la base muchas están activas. |
| I2 | Reclutador | Edito una oferta o le doy Activar/Desactivar, parece que funciona, pero al recargar todo está igual que antes. |
| I3 | Diseño | El formulario de Editar no se parece al de Crear ni a la imagen de referencia: los campos no están alineados y los botones no tienen estilo. |
| I4 | Reclutador | En Editar oferta, el botón "Volver" me lleva a un error 404. |
| I5 | Reclutador | Cuando guardo en Editar oferta no sale ningún mensaje y después la página muestra un 404. |
| I6 | QA | En Crear oferta se puede guardar con el título, la descripción, la ubicación o el contrato vacíos, o con textos de más de 120 caracteres. Y cuando falla solo dice "Datos inválidos", sin decir cuál campo. |
| I7 | Candidato | La fecha de las ofertas sale mal: una que se publicó ayer dice "Hoy" y una de hace 3 días dice "Hace 2 días". Depende de la hora en que entre. |
| I8 | Candidato | El tipo de contrato sale en inglés ("FullTime", "Internship"), tanto en las ofertas como en el filtro. |
| I9 | Candidato | El buscador dice "Buscar por título o descripción", pero si busco una palabra de la descripción no encuentra nada. |
| I10 | Seguridad | Si se cambia el tipo de contrato antes de enviarlo (por ejemplo, desde las herramientas del navegador), sale una página de error 500. |
| I11 | QA | En el servidor de QA los salarios salen con otro símbolo de moneda y otros separadores de miles que en desarrollo. |

Para dar un error por resuelto:

- Tiene que estar corregido y se tiene que poder comprobar.
- Si es algo que podría volver a pasar, deje una prueba automática que lo detecte.
- La consola del navegador no debe mostrar errores en las pantallas que tocó.

## Parte 2: funcionalidades

F1 y F2 son obligatorias. De F3, F4 y F5 haga las que le alcancen, en el orden que le parezca más importante. En `DECISIONS.md` cuéntenos por qué eligió ese orden.

### F1. Guardar las ediciones y los cambios de estado (obligatoria)

Hoy lo que se cambia en Editar y en Activar/Desactivar no se guarda en la base.

- Termine la actualización en la capa de datos y úsela en Editar y en Activar/Desactivar.
- Activar/Desactivar debe cambiar **solo** `IsActive`. Ningún otro campo puede cambiar, sobre todo el tipo de contrato.
- Cada vez que se actualiza una oferta, guarde `UpdatedAt` en UTC.
- **Ediciones al mismo tiempo:** si dos reclutadores editan la misma oferta a la vez, el segundo que guarde no puede borrar sin aviso lo que hizo el primero. Debe ver un mensaje claro y poder recargar los datos.
- Si cambia la estructura de la base, entregue un script que se pueda correr varias veces sin que falle.

### F2. Postulación de verdad (obligatoria)

Hoy el botón "Aplicar" no guarda nada: solo escribe en el log de depuración, y además escribe el correo del candidato.

- Guarde las postulaciones con la oferta, el nombre, el correo y la fecha.
- Valide en el servidor el nombre (máximo 120 caracteres) y que el correo tenga un formato válido.
- Solo se puede postular a ofertas activas, y una sola vez por correo en cada oferta. Esto se tiene que cumplir incluso si llegan dos solicitudes al mismo tiempo.
- El candidato debe ver un mensaje claro si la postulación se guardó, si ya se había postulado o si hubo un error.
- En el listado del reclutador se debe ver cuántas postulaciones tiene cada oferta.
- No puede quedar ningún dato personal en los logs.

### F3. Listado que aguante muchas ofertas

Hoy el listado del candidato carga todas las ofertas y las filtra en el navegador. Además, el selector "Ordenar" no hace nada. La idea es que el portal llegue a tener decenas de miles de ofertas.

- Los filtros (texto, ciudad y contrato), el orden y la paginación de 12 ofertas por página se deben resolver en el servidor.
- Opciones de orden: `date_desc` (la de siempre), `date_asc`, `salary_desc` y `salary_asc`. El orden se mantiene al cambiar de filtro o de página.
- La búsqueda debe quedar en la URL, para poder compartirla o recargar la página sin perderla.
- Cuéntenos qué índices usa la consulta y si crearía alguno nuevo.

Si no hace F3, por lo menos haga que el orden funcione en el navegador (la función `applySort` en `Views/Home/Index.cshtml`), con JavaScript sin librerías y sin romper los filtros que ya existen.

### F4. Proteger el módulo del reclutador

Hoy cualquier persona puede crear, editar o eliminar ofertas.

- Pida inicio de sesión y permisos para entrar al módulo del reclutador. La parte del candidato sigue abierta para todos.
- Escoja cómo hacerlo y explíquenos: qué cubre, dónde guarda las contraseñas y cómo crearía el primer usuario.

### F5. Eliminar sin borrar y llevar historial

- Al eliminar una oferta no se borra de la base: deja de verse en las dos partes del portal y sus postulaciones se conservan.
- Guarde quién y cuándo creó, modificó o eliminó cada oferta.

## Parte 3: calidad del código

Las pruebas (C1) son obligatorias para lo que entregue. De C2 a C4 son opcionales.

### C1. Pruebas automáticas (obligatoria)

La solución no tiene pruebas. Agregue un proyecto de pruebas (MSTest, NUnit o xUnit) que cubra por lo menos:

- Las reglas de F1 y F2: que Activar/Desactivar no cambie otros campos, el caso de dos personas editando al mismo tiempo y la postulación repetida.
- La configuración de AutoMapper (con `AssertConfigurationIsValid` o algo parecido).
- Al menos una prueba contra una base de datos real. Si no la hace, explique por qué y cómo la haría.

Las pruebas se deben poder correr con un solo comando. Déjelo escrito.

### C2. Inyección de dependencias

Hoy los servicios y controladores reciben lo que necesitan por propiedades públicas (`PropertiesAutowired`). Mire también quién crea y quién cierra `AppDbContext`, `UnitOfWork` y los repositorios. Si cree que hay una mejor forma de hacerlo, cámbielo y cuéntenos por qué.

### C3. Manejo de errores y logs

- Maneje las excepciones en un solo lugar, y que las peticiones AJAX siempre reciban una respuesta JSON con el mismo formato.
- Agregue logs con la librería que prefiera, sin datos personales.
- Ningún error debe dejar al usuario sin un mensaje ni dejar un botón bloqueado.

### C4. Revisión de código

Revise la solución como si fuera un pull request de un compañero. En `DECISIONS.md` anote los problemas que encuentre y que no haya corregido: de diseño, rendimiento, seguridad, datos o mantenimiento. Para cada uno ponga el archivo, qué puede pasar, qué tan grave es (alta, media o baja) y cómo lo arreglaría.

No queremos una lista larga. Queremos los problemas que de verdad importan, ordenados por gravedad.

## Parte 4: preguntas

Respóndalas en `DECISIONS.md`, con máximo 200 palabras cada una. Preferimos respuestas claras que expliquen pros y contras, no respuestas largas.

1. **Migración.** El negocio quiere pasar JobBoard a .NET 8 sin dejar de entregar funcionalidades nuevas. ¿Cómo lo haría, en qué orden y qué riesgos ve?
2. **Acceso a datos.** La solución usa un repositorio genérico y un UnitOfWork encima de EF6. ¿Sirven de algo aquí o sobran? ¿Qué cambiaría y qué dejaría?
3. **Tráfico.** Durante una campaña, el listado de ofertas recibe 50 veces más visitas de lo normal. ¿Qué se rompería primero y qué haría antes, durante y después de la campaña?
4. **Error en producción.** Después de un despliegue, algunos reclutadores dicen que sus cambios "desaparecen" a veces. ¿Cómo lo investigaría, paso a paso, y qué información pediría?
5. **Equipo.** Un desarrollador junior abre un pull request que funciona, pero repite la misma lógica de negocio en tres controladores. ¿Cómo lo revisaría y qué le diría?

## Qué entregar y reunión de cierre

Entréguenos un repositorio git (un enlace, o un .zip que incluya la carpeta `.git`) con:

- [ ] El código funcionando, sin las carpetas `bin`, `obj` ni `.vs`.
- [ ] Los scripts SQL, si cambió la base. Se deben poder correr varias veces sin fallar.
- [ ] El proyecto de pruebas y el comando para correrlo.
- [ ] Un `DECISIONS.md` con: la causa de cada error, las decisiones que tomó y por qué, en qué orden trabajó y qué dejó por fuera, lo que encontró en la revisión de código, las respuestas de la Parte 4, lo que supuso cuando algo no estaba claro, y para qué usó IA.
