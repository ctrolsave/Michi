# Michi

Un gatito (del pelaje que elijas) que vive en un costado de la pantalla, con su propio teclado y su propio mouse.

- **Cuando movés el mouse**, él pone la patita en el suyo y lo mueve (y aprieta los botones cuando hacés clic). Si dejás el mouse quieto, apoya la patita en el teclado.
- **Cuando escribís**, teclea en su tecladito y salen teclitas flotando con la letra que apretaste.
- **Si le hacés clic en la cabeza**, cierra los ojitos, se sonroja y le salen corazones y "prrr". Pasar el puntero por arriba no cuenta: los mimos son con clic (podés dejar el botón apretado y arrastrar).
- **Si le hacés clic en el lomo**, entrecierra los ojos y levanta la cola temblando.
- **Si le hacés clic en la cola, se enoja**: pupilas finitas, orejas para atrás, colmillos, cola esponjada y "hss!". Mientras está enojado no quiere mimos.
- **Si pasás el puntero cerca y no le hacés mimos**, le tira zarpazos con la patita de ese lado.
- Te sigue el puntero con la mirada y parpadea. Si no hacés nada por un minuto, se hace un pan (con las patitas adentro) y se duerme recostado de costado, con unas Z bien grandes.
- **Cuando suena música en la PC**, se pone unos auriculares y mueve la cabeza al ritmo, con notitas flotando. Mientras escucha no se duerme.
- **Al salir**, tira el teclado y el mouse de un manotazo y se va caminando por el costado más cercano de la pantalla.

## Descargar

1. Bajá `Michi-Setup.exe` de la sección [Releases](../../releases).
2. Abrilo y tocá **Instalar**. Se instala solo para tu usuario y no pide permisos de administrador. El gato aparece abajo a la derecha.
3. Para quitarlo: Configuración > Aplicaciones > Michi > Desinstalar.

> [!WARNING]
> **Es normal que Windows avise "Windows protegió tu PC" (SmartScreen).**
> Pasa con casi todos los programas nuevos de estudios chicos. Windows muestra ese aviso hasta que muchas personas bajan el programa, o cuando su firma no la emitió una autoridad comercial paga, como en este caso: el certificado es propio de Ctrl + Save Design Studio. No quiere decir que tenga un virus.
>
> Para seguir, tocá **Más información** y después **Ejecutar de todas formas**. Ahí va a decir "Editor desconocido": es esperable con un certificado propio.

Para comprobar que el archivo es el original, compará su SHA-256 con el de `SHA256SUMS.txt` del release:

```powershell
Get-FileHash .\Michi-Setup.exe
```

## Uso

- **Moverlo:** arrastralo desde el teclado, el mouse o cualquier parte que no sea el gato.
- **Menú:** clic derecho sobre el gato o sobre su ícono en la bandeja (al lado del reloj). Tiene:
  - Tamaño (chico, mediano, grande, enorme).
  - Pelaje, cada uno con su nombre y su color entre paréntesis: Paty Marie (blanca, ojos verde clarito), Agatha (naranja con pecho blanco), Samantha (negra), Mephisto (tuxedo, con un corazoncito negro en el pecho), Lucifer (gris con pecho blanco), Anvorgueso (tuxedo carita negra), Tigrito (marrón atigrado) y Naranjoso (naranja atigrado). Los de carita negra tienen la nariz y la boquita rosadas para que se les noten. El ícono de la bandeja cambia con el pelaje.
  - Teclitas flotantes, prendidas o apagadas.
  - **Mostrar las letras**: si la apagás, las teclitas salen en blanco. Sirve para escribir contraseñas con el gato a la vista.
  - Siempre encima de las ventanas.
  - Abrir al iniciar Windows.
  - Volver a la esquina (también con doble clic en el ícono de la bandeja).
  - Donar a Ctrl + Save Design Studio.
  - Salir (se despide yéndose caminando).

Los ajustes se guardan en `%APPDATA%\Michi\ajustes.txt`.

## Privacidad

Para ver qué tecla apretás, Michi usa un gancho de teclado de Windows. Las teclas **solo se dibujan en pantalla**: no se guardan en ningún archivo ni se mandan a ningún lado, y el programa no se conecta a internet. Por usar ese gancho, algún antivirus puede desconfiar de él. El programa está firmado por Ctrl + Save Design Studio.

Para saber si suena música, Michi solo mira el nivel de volumen de la salida de audio: no graba ni escucha lo que suena.

Windows no deja que un programa común vea lo que escribís en ventanas abiertas como administrador. Ahí el gato no teclea.

## Compilar

```powershell
.\build.ps1
```

Usa el `csc` de .NET Framework 4 que viene con Windows. Deja en `dist\` `Michi.exe`, `Michi-Setup.exe` (que lleva el programa adentro) y `SHA256SUMS.txt`, y firma los `.exe` con el certificado de Ctrl + Save Design Studio. La clave privada está solo en la PC del estudio: sin ella, la compilación se corta. Una copia sin esa firma avisa que fue modificada y se cierra. El ícono (`icono.ico`) lo dibuja el mismo programa la primera vez.

## ¿Te gustó? Invitame un café

Michi es gratis. Si te gustó y querés apoyar a Ctrl + Save Design Studio para que siga haciendo programas así:

- Desde Argentina, en pesos con Mercado Pago: [cafecito.app/controlsave](https://cafecito.app/controlsave)
- Desde cualquier país, en dólares con PayPal: [ko-fi.com/controlsave](https://ko-fi.com/controlsave)

También está en el gato: clic derecho > *Donar a Ctrl + Save Design Studio*.

---

Proyecto elaborado por Ctrl + Save Design Studio

Copyright (c) 2026 Ctrl + Save Design Studio. Todos los derechos reservados.
