# ClaimActivityPermissions

`ClaimActivityPermissions` permite abrir acciones concretas dentro de claims de Vintage Story sin conceder permiso general de construir o romper.

El mod esta pensado para ciudades protegidas, mercados, talleres publicos, zonas agricolas, carboneras, hornos de pozo y otros espacios administrados donde los jugadores necesitan interactuar con mecanicas concretas, pero no deberian poder modificar libremente la estructura.

## Resumen

- Mod universal: debe estar instalado en servidor y cliente.
- Compatible con Vintage Story `1.22.x`.
- La autoridad real esta en el servidor.
- Solo actua dentro de claims que coinciden con reglas configuradas.
- Cada actividad tiene su propio privilegio configurable.
- Puede exigir acceso vanilla `Use` dentro de la claim.
- No sustituye el sistema de claims de vanilla: lo complementa con excepciones controladas.

## Alcance Actual

Este mod esta pensado actualmente para claims administradas por el servidor, no como una herramienta autoservicio para cualquier propietario de claim.

El motivo es que las reglas se definen en `ModConfig/claimactivitypermissions.json`, por lo que hace falta acceso directo a los ficheros de configuracion del servidor. Ademas, el mod no gestiona una interfaz para que cada jugador administre sus propias reglas ni valida el propietario de cada claim como parte de un flujo de administracion por usuario.

Para que el sistema fuese adecuado para todas las claims de jugadores haria falta una capa adicional: interfaz de gestion en juego, permisos de edicion por propietario de claim, validacion del propietario real de cada claim y persistencia segura de reglas creadas por usuarios. Mientras eso no exista, usalo como herramienta de administracion del servidor.

## Actividades

Las actividades configurables son:

- `Farming`: plantar, abonar, cosechar y, si se configura, retirar cultivos.
- `Foraging`: recoger recursos naturales concretos como hierba, juncos, papiros, setas o hierba seca configurada.
- `Forestry`: talar bloques permitidos, romper hojas y plantar semillas/arboles configurados.
- `Maintenance`: excepciones practicas de bajo riesgo, como antorchas, cubos, carteles de Billposting, embarcaciones colocables u otros bloques/objetos definidos por configuracion.
- `Knapping`: tallar pedernal o piedra sin abrir build/break general.
- `Reinforcement`: reforzar o bloquear bloques permitidos dentro de claims concretas.
- `Toolsmithing`: usar estaciones del mod Toolsmith sin permitir recoger o romper toda la zona.
- `SignWriting`: editar carteles permitidos y proteger carteles escritos por administradores.
- `PitKilnWork`: trabajar con hornos de pozo, arcilla cruda y hornos bajos en zonas preparadas.
- `CharcoalBurning`: montar y usar carboneras en claims dedicadas.
- `PanningWork`: colocar, recoger y batear arena, grava, arena ondulada o suelo oseo bateable en claims pequenas dedicadas al bateo.
- `HarvestProcessing`: secar y procesar haces de cosecha de Art of Growing en claims dedicadas.
- `Beekeeping`: recoger, usar y recolocar colmenas permitidas sobre soportes permitidos.
- `InteractionRestrictions`: denegar acciones concretas, por ejemplo impedir recoger moldes o bases de colmena en talleres publicos.

## Configuracion

El servidor genera la configuracion en:

```text
ModConfig/claimactivitypermissions.json
```

Las plantillas comentadas estan en:

```text
claimactivitypermissions.template.es.jsonc
claimactivitypermissions.template.jsonc
```

Usa esas plantillas como referencia, pero aplica los cambios reales en `ModConfig/claimactivitypermissions.json`.

Flujo recomendado:

1. Define una claim con descripcion clara.
2. Crea una regla en `Claims`.
3. Limita la regla con `AllowedClaimDescriptions` siempre que sea posible.
4. Activa solo las actividades necesarias para esa zona.
5. Concede al rol o jugador el privilegio configurado, por ejemplo `cityfarm`, `cityknap` o `citymaintenance`.
6. Prueba con un jugador no administrador.
7. Usa `/claimactivitypermissions diagnose` si algo no aplica como esperas.

Si `AllowedClaimIds`, `AllowedClaimOwnerNames` y `AllowedClaimDescriptions` estan vacios, la regla puede aplicar a cualquier claim. Esto es comodo para pruebas, pero en servidores reales conviene acotar las reglas por descripcion o propietario.

## Comandos

El comando de diagnostico es:

```text
/claimactivitypermissions diagnose
```

Tambien tiene alias corto:

```text
/cap diagnose
```

Requiere privilegio `controlserver` y debe ejecutarlo un jugador dentro del juego. No esta pensado para usuarios normales.

Sirve para inspeccionar la posicion actual o el bloque que estas mirando y ver:

- claims activas en esa posicion,
- reglas de configuracion que coinciden,
- actividades candidatas,
- privilegios requeridos,
- acceso vanilla `Use`,
- estado de parches Harmony y compatibilidades.

Campos utiles de la salida:

- `Matching rules`: si esta vacio, la posicion no coincide con ninguna regla configurada.
- `Activity candidates`: indica si alguna actividad podria permitir `Use` o `BuildOrBreak`.
- `allowedByConfig`: la actividad permite esa accion en configuracion.
- `privilege` / `hasPrivilege`: privilegio requerido y si el jugador lo tiene.
- `requireUseAccess` / `hasUseAccess`: si exige acceso vanilla `Use` y si el jugador lo tiene.
- `placement=true`: la accion se esta evaluando como colocacion.

Usalo cuando una accion deberia funcionar pero aparece un mensaje de proteccion, por ejemplo al tallar, forrajear, usar estaciones, colocar antorchas/cubos/carteles o diagnosticar claims anidadas.

El comando no recarga configuracion, no concede permisos, no modifica claims, no protege carteles y no esta pensado para ejecutarse desde consola de servidor porque necesita una posicion de jugador.

## Datos Persistentes

La configuracion vive en `ModConfig`, pero los datos persistentes del mod no.

Por ejemplo, las protecciones de `SignWriting` se guardan en:

```text
ModData/<uid-del-mundo>/claimactivitypermissions/signwriting.state.json
```

Ese fichero conserva que carteles han sido protegidos por edicion de administrador. No lo borres salvo que quieras perder esas protecciones.

## Notas De Uso

- Mantener `RequireUseAccess` en `true` suele ser lo mas seguro.
- Activa `LogDelegatedActions` solo durante pruebas o investigacion; en produccion puede generar mucho ruido.
- Evita reglas demasiado generales si hay claims anidadas o zonas con permisos distintos.
- `Maintenance` es util para excepciones simples, pero mecanicas complejas suelen merecer actividad propia.
- `Maintenance.AllowedHeldItemCodePrefixes` y `AllowedHeldItemCodes` permiten abrir objetos en mano que colocan entidades o construcciones, como canoas o rodillos de construccion de barcos, sin conceder build/break general.
- `Maintenance.HeldItemPlacementTargetRestrictions` permite limitar esos objetos en mano a bloques objetivo concretos, por ejemplo embarcaciones solo sobre `game:saltwater-`.
- `PanningWork` es preferible a `Maintenance` para bateo porque separa los bloques que pueden colocarse/recogerse de los bloques objetivo sobre los que se permite usar un plato cargado dentro del agua.
- `HarvestProcessing` es preferible a `Farming` para secaderos de Art of Growing porque separa la cosecha en campo de la fase post-cosecha: amontonar haces, secarlos e interactuar con `artofgrowing:haystorage`.
- `InteractionRestrictions` sirve para bloquear acciones incluso cuando otra actividad o el `Use` vanilla permite interactuar.
- Tras actualizar mods externos, prueba de nuevo las actividades que dependen de Harmony o compatibilidad especifica.

## Compatibilidad

El mod incluye compatibilidades y parches para mecanicas concretas detectadas durante el desarrollo, incluyendo integraciones con sistemas como OverlapClaims, Billposting, Toolsmith, From Golden Combs y CoreOfArts cuando estan presentes.

Las compatibilidades opcionales se omiten si el mod correspondiente no esta instalado. Aun asi, cualquier mod externo que cambie clases internas de interaccion puede requerir revisar el parche.

## Changelog 1.1.0

- Refactor del motor interno de permisos por actividad.
- Separacion de configuracion, resolucion de claims, diagnostico y compatibilidades.
- Anadido diagnostico con `/claimactivitypermissions diagnose` y alias `/cap diagnose`.
- Anadidas actividades avanzadas para Toolsmithing, SignWriting, PitKilnWork, CharcoalBurning, Beekeeping y Forestry.
- Anadidas restricciones explicitas de interaccion.
- Anadido almacenamiento persistente para carteles protegidos por administrador.
- Mejorada compatibilidad con mecanicas de cubos, carteles, billposting, apicultura y estaciones publicas.
- Anadido soporte configurable de `Maintenance` para objetos en mano que colocan entidades o construcciones, como embarcaciones vanilla y canoas de BarkCanoe.
- Anadida actividad `PanningWork` para claims dedicadas al bateo.
- Anadida actividad `HarvestProcessing` para secado y procesado post-cosecha de Art of Growing.

## Changelog 1.0.0

- Primer prototipo de permisos delegados de actividad dentro de claims.
- Farming, Foraging, Maintenance, Knapping y Reinforcement.
- Configuracion por claim, privilegio, acceso `Use` y filtros de bloque.
