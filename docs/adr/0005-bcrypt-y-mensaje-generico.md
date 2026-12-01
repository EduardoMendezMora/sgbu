# ADR 0005: Contraseñas con BCrypt y mensaje de login genérico

**Estado:** aceptada.

## Contexto

El enunciado pide contraseñas cifradas con BCrypt. Además, el login no debe ayudar a adivinar qué usuarios existen.

## Decisión

- `BCrypt.Net-Next` con factor de trabajo 11. Solo se guarda el hash (60 caracteres, con su *salt* incluido).
- El login acepta correo o carné.
- Si el usuario no existe o la clave está mal, el mensaje es el mismo: *"Usuario o contraseña incorrectos."* Los dos casos se auditan como `LOGIN_FALLIDO`.
- El respaldo XML **no** incluye los hashes.

## Alternativas consideradas

- *SHA-256:* es demasiado rápido y por eso fácil de atacar por fuerza bruta.
- *Mensajes distintos para cada caso:* revelarían qué correos están registrados.

## Consecuencias

- (+) Aunque se roben la base, las contraseñas no se pueden leer.
- (−) Cada login tarda unos 100–200 ms a propósito.
- (−) Los usuarios importados por XML quedan sin contraseña usable, así que entran inactivos.
