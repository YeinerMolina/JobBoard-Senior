# Decisiones

## 1. Para qué se utilizó la IA

La IA se usó como una herramienta para ejecutar varias tareas a la vez: confirmar y precisar la causa de los errores que ya se habían revisado, proponer opciones, escribir el código y las pruebas según las instrucciones dadas, hacer pruebas preliminares para descartar errores antes de la revisión final, y ayudar en la redacción de este documento.

El papel del desarrollador fue de orquestador y revisor: definir qué hacer y cómo, elegir entre las opciones, revisar el código y la funcionalidad, y aprobar cada cambio antes de integrarlo.

## 2. Orden de trabajo y tiempos

El portal ya está en producción, así que se priorizó corregir los errores reportados antes de cualquier desarrollo nuevo. El orden fue primero la página del reclutador, por ser el flujo interno, y después el home, por ser el flujo que viene de afuera:

1. **Reclutador:** I1, I11, I6, I2, I3, I4, I5, I10.
2. **Home:** I7, I8, I9.

Después se hizo un refactor, y sobre esa estructura F1, F2 y F3. C1 se construyó a medida que avanzaba el trabajo: primero las pruebas del refactor y de los errores corregidos, y después las de F1, F2 y F3, cada una con sus respectivas pruebas.

Las actividades de una misma fila se hicieron en paralelo, y su tiempo se cuenta una sola vez:

| Actividades                             | Tiempo         |
| --------------------------------------- | -------------- |
| Entender y priorizar los errores        | 29 min         |
| I1                                      | 9 min          |
| I11 e I6, en paralelo                   | 40 min         |
| Análisis del salario en los formularios | 14 min         |
| I2, análisis de la causa                | 11 min         |
| I3                                      | 6 min          |
| I4, I5, I10 e I7, en paralelo           | 59 min         |
| I8 y análisis de I9, en paralelo        | 17 min         |
| Diseño de F1 y de las pruebas           | 8 min          |
| Refactor                                | 31 min         |
| C1, F1 y ajuste de I11, en paralelo     | 50 min         |
| Integración de F1                       | 6 min          |
| F2, F3 y pruebas de F1, en paralelo     | 45 min         |
| Integración de F2 y F3                  | 32 min         |
| **Total**                               | **5 h 57 min** |

Aparte, entender el proyecto y montar el ambiente tomó alrededor de 1 h 30 min, sin medición exacta. El total tampoco incluye la redacción de este documento.

**Qué quedó por fuera, por tiempo:** F4, F5, C3 y C4. I4 quedó sin resolver porque no se pudo replicar.

## 3. Actividades realizadas

### I1. Todas las ofertas salían como Inactiva

- **Causa:** el controlador copiaba los datos de la oferta a la vista campo por campo y omitía `IsActive`, que quedaba en `false`.
- **Solución:** asignar `IsActive` en el controlador, que es donde se perdía el valor.

### I2. Editar y Activar/Desactivar no guardaban

- **Causa:** las dos acciones respondían que todo salió bien sin guardar, porque el servicio no tenía métodos de actualización.
- **Solución:** se resolvió con F1, porque implicaba desarrollo nuevo y no la corrección de un error.

### I3. El formulario de Editar no se parecía al de Crear

- **Causa:** los campos estaban sueltos, sin la tarjeta ni las columnas de Crear, y los botones no tenían clases de Bootstrap.
- **Solución:** usar las mismas clases y distribución de Crear, con etiquetas semánticas.

### I4. "Volver" en Editar lleva a un 404

- **Estado:** sin resolver. No se pudo replicar el error y no hay información suficiente para intentar corregirlo. El botón lleva a `/Recruiter?area=Recruiter` y responde bien. Se procedió a continuar con los demás puntos.

### I5. Guardar en Editar no mostraba mensaje y terminaba en 404

- **Causa:** después de guardar, la página redirigía a `/Offer/Edit`, un controlador que no existe, y por eso no se llegaba a ver el mensaje.
- **Solución:** redirigir al listado, que ya muestra el aviso que deja el servidor.

### I6. Crear no validaba ni decía qué campo falló

- **Causa:** el formulario no declaraba reglas de validación, la respuesta no decía qué campo falló y la pantalla la descartaba.
- **Solución:** declarar las reglas en el modelo, para que apliquen en el navegador y en el servidor, y mostrar cada error junto a su campo. Los textos con solo espacios también se validan en el navegador, para que el usuario vea el error sin esperar una petición HTTP.

### I7. La fecha de las ofertas dependía de la hora de la visita

- **Causa:** la fecha ya estaba en UTC y se convertía otra vez como si fuera local, y además se contaban bloques de 24 horas en lugar de días.
- **Solución:** restar días del calendario, sin las horas, en la zona horaria del navegador, para que cada candidato vea "Hoy" y "Ayer" según su propia fecha.

### I8. El tipo de contrato salía en inglés

- **Causa:** la vista mostraba el nombre interno del enum, aunque el nombre en español ya estaba declarado.
- **Solución:** el controlador envía también el nombre en español. La función que lo lee era privada de `RecruiterController`; se movió a `JobBoard.Common`, sin cambiar lo que hace, para que la usen los dos controladores.

### I9. La búsqueda no encontraba texto de la descripción

- **Causa:** el buscador solo comparaba con el título, y la descripción no llegaba a la página.
- **Solución:** se resolvió con F3, porque la búsqueda debe hacerla el servidor en lugar de ampliar un filtro del navegador que se iba a reemplazar.

### I10. Error 500 al alterar el tipo de contrato

- **Causa:** MVC acepta cualquier número como tipo de contrato, y un valor como 99 chocaba con la restricción de la tabla al guardar.
- **Solución:** la pantalla ya recibe del servidor los valores válidos, así que bastó con validar: el navegador no deja enviar un valor fuera de la lista y el servidor responde 400 si llega uno.

### I11. La moneda cambiaba según el servidor

- **Causa:** el salario se formateaba sin indicar cultura, así que dependía de la configuración regional del servidor.
- **Solución:** fijar la cultura en `Web.config`. Primero fue es-CO, porque los salarios están en pesos colombianos, pero el servidor usaba coma decimal y los campos numéricos del navegador usan punto: Editar mostraba el salario vacío y se rechazaban los decimales. Se cambió a en-US, que usa el mismo separador que el navegador. El formato es el mismo en todos los servidores.

### Refactor a 4 capas

Se hizo después de corregir los errores y antes de F1, para que los desarrollos nuevos nacieran con la estructura definitiva. La razón está en la sección 4. Las capas son:

- **Controlador:** solo HTTP y mapeo.
- **Filtro de acción:** validación del formulario antes de la acción. Es el equivalente de un middleware en MVC 5.
- **Servicio:** lógica de negocio y mapeos.
- **Repositorio:** solo acceso a la base.

Las dependencias se reciben por constructor.

### F1. Guardar las ediciones y los cambios de estado

- **En dos partes:** Editar pasa por el formulario y guarda todos los campos. Activar/Desactivar tiene su propio método, que cambia solo el estado y no pasa por el formulario, para que no pueda tocar ningún otro campo.
- **Ediciones al mismo tiempo:** SQL Server cambia la columna `ROWVERSION` en cada guardado. El formulario envía la versión que leyó y, si ya cambió, no se guarda y se avisa, con la opción de recargar los datos.
- **Pruebas:** que Activar/Desactivar no cambie otros campos, el caso de dos personas editando la misma oferta y los guardados simultáneos.

### F2. Postulaciones

- Las postulaciones se guardan en una tabla nueva, `JobApplications`, relacionada con la oferta por su id.
- Antes de guardar, el servidor siempre valida que la oferta exista y siga activa.
- Un índice único de oferta y correo impide postularse dos veces, también cuando llegan dos solicitudes al mismo tiempo. El mismo índice sirve para contar las postulaciones en el listado del reclutador.
- Una oferta con postulaciones no se elimina, solo se desactiva, para no perder los datos de los candidatos.
- **Pruebas:** la postulación repetida, también con dos solicitudes simultáneas, las ofertas inactivas y la validación de los campos.

### F3. Listado en el servidor

- **Por qué se escogió primero:** se escogió F3 sobre F4 y F5 porque es un desarrollo que ayuda a solucionar uno de los errores reportados, I9.
- El texto busca en el título y la descripción. Los filtros, el orden y la paginación de 12 se resuelven en el servidor, y la búsqueda queda en la URL.
- **Índices**
  - **Orden por fecha:** usa `IX_JobOffers_IsActive_PublishedAt`.
  - **Orden por salario:** no usa ningún índice y recorre la tabla; con más volumen se crearía uno por `(IsActive, Salary)`.
  - **Texto:** no puede usar un índice normal, porque busca en medio del texto.

### C1. Pruebas automáticas

C1 se construyó a medida que avanzaba el trabajo: primero las pruebas del refactor y de los errores corregidos, y después las de F1, F2 y F3, cada una con sus respectivas pruebas.

- **Herramientas:** MSTest con Moq, por conocerlos de proyectos anteriores. Cada prueba valida una regla del sistema y su resultado, por ejemplo que actualizar no permita un 99 como tipo de contrato.
- **Base de datos:** lo que depende de la base se prueba contra un SQL Server real. Cada clase de pruebas crea una base temporal con `scripts.sql` y la borra al terminar.
- **Cómo se corren:** `powershell -ExecutionPolicy Bypass -File test.ps1` desde la raíz; compila y corre todo. Si la solución ya está compilada en Visual Studio, también sirve `dotnet test JobBoard.EE/JobBoard.Tests --no-build`.
- **Aclaración:** las pruebas no levantan la base de datos. Se tomó de esta forma porque se asume que siempre hay un SQL Server de pruebas funcionando. Si no lo hay, se puede levantar con `docker compose up -d`.

## 4. Revisión de código

Esto es lo que se encontró en el código recibido y la razón por la que se hizo el refactor. La revisión formal que pide C4 no se hizo por tiempo.

- **Responsabilidades mezcladas en los controladores:** validaban, copiaban los datos a mano y respondían. Olvidar un campo en esa copia causó I1.
- **Validación repetida:** Crear y Editar tenían el mismo bloque de validación.
- **Acceso a datos fuera de su capa:** el repositorio genérico exponía `IQueryable`, y las consultas terminaban en el servicio.
- **Dependencias por propiedades públicas:** no era explícito qué necesitaba cada clase, y eso dificultaba probarlas.

## 5. Supuestos y ambiente

- **Base de datos:** se usó SQL Server 2022 en Docker (`compose.yml`), por ser un ambiente de prueba temporal.
- **Cadena de conexión:** `AppDbConnection` se lee de `ConnectionStrings.config`, que no se versiona. Se crea a partir de `ConnectionStrings.example.config`.
- **Cambios en la base:** la columna de versión de F1 y la tabla de F2 están al final de `scripts.sql`, que se puede correr varias veces.
- **I3:** la imagen de referencia no venía en el repositorio, así que se tomó como modelo el formulario de Crear.
- **I6:** el reporte habla de más de 120 caracteres sin decir en qué campos. Se aplicó 120 al título y la ubicación, y 4000 a la descripción, que son los tamaños de las columnas.
- **F1:** Activar/Desactivar también registra `UpdatedAt`, porque el enunciado lo pide en cada actualización.

## 6. Respuestas de la Parte 4

### 1. Migración

El riesgo principal de migrar este proyecto a .NET 8.0 es que en esta versión no existe `System.Web`. Aunque hay adaptadores, eso no significa que una migración directa vaya a funcionar.

En este punto el proyecto aún es pequeño y se podría sugerir una migración completa en otro proyecto, donde se harían las funcionalidades nuevas. Si esto no es posible, haría una migración por partes, con un proxy intermedio que redirija el tráfico a un proyecto u otro según la funcionalidad. Toda funcionalidad nueva se haría en el proyecto de .NET 8.0, mientras se migra de a poco el proyecto legacy.

Primero migraría el Home y después el Recruiter, empezando por toda la base del backend y después la parte web.

### 2. Acceso a datos

El repositorio genérico había que cambiarlo, porque se planea expandir la funcionalidad con nuevas tablas, como las postulaciones y, más adelante, el inicio de sesión. Además, exponía `IQueryable`, lo que provocaba que las consultas se construyeran en el servicio.

Se cambió por un repositorio para cada tabla. Según las necesidades del proyecto, se podría considerar uno solo por módulo de negocio.

El `UnitOfWork` a primera vista no parece tener mucha funcionalidad, y EF6 ya guarda los cambios de un `SaveChanges` en una sola transacción. Aun así lo dejaría, para que el servicio no esté relacionado directamente con la base de datos y se pueda aplicar inversión de dependencias, y así desacoplar el servicio del contexto. Además, el proyecto se planea extender y serviría para operar sobre diferentes entidades sin dejar estados inconsistentes.

### 3. Tráfico

Hoy no hay caché y cada visita al listado consulta varias veces la base de datos, así que sin preparación sería lo primero en saturarse. Con caché, lo primero en romperse sería el backend, por la cantidad de peticiones.

**Antes:** usaría caché para que no todas las peticiones lleguen a la base de datos, sino que el backend ya tenga la información. Dependiendo de cómo esté montado el proyecto, colocaría réplicas para balancear la carga, e incluso consideraría un *rate limit* por IP para controlar el tráfico.

**Durante:** monitoreo constante del estado de los servicios. De ser posible, usaría herramientas como Grafana con alertas, para estar al tanto del hardware y del sistema.

**Después:** validaría cómo está el tráfico y reduciría las réplicas.

### 4. Error en producción

1. **Pedir información:** a qué horas ocurrió, qué cambios desaparecieron y qué estaban haciendo antes.
2. **Comparar versiones:** revisar qué cambió desde la versión anterior, en el código y en los scripts de la base. Si el problema es grave, volver a la versión anterior.
3. **Revisar los logs** del servidor o del sistema de logs que haya.
4. **Validar la columna `UpdatedAt`,** para saber si el cambio llegó a la base de datos o se perdió antes.
5. **Explicar el "a veces":** revisar si algo difiere entre peticiones, como un servidor con la versión vieja o una caché sin invalidar.
6. **Replicar:** si falta información, obtener una petición que no guardó los datos, por ejemplo como comando cURL, e intentar replicarla en un ambiente de pruebas, depurando y agregando más logs hasta reproducir el error.

### 5. Equipo

Dependiendo del tipo de lógica que se esté repitiendo, le sugeriría extraerla en un servicio o en una clase de mapeo compartida. Si es lógica de negocio, iría en un servicio; si es otro tipo de lógica, varía según la arquitectura del proyecto, como se hizo con la traducción del tipo de contrato.

En cada archivo con la lógica repetida le indicaría qué puede extraer y a qué parte del proyecto llevarlo, para que se mantenga la funcionalidad y se siga la arquitectura del proyecto.
