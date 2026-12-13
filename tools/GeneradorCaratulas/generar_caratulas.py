"""Genera las carátulas de marcador de posición (PNG 600x800, proporción 3:4).

Cada juego tiene un color distinto y su título escrito. Se pueden sustituir
por las carátulas reales guardándolas con el mismo nombre en la carpeta
Practica1_PortalVideojuegos/Caratulas.

Uso:  python tools/GeneradorCaratulas/generar_caratulas.py
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

RAIZ = Path(__file__).resolve().parents[2]
CARATULAS = RAIZ / "Practica1_PortalVideojuegos" / "Caratulas"
SIN_CARATULA = RAIZ / "Catalogo.Componentes" / "Recursos" / "sin_caratula.png"
FUENTES = Path("C:/Windows/Fonts")
ANCHO, ALTO = 600, 800

JUEGOS = [
    ("elden_ring.png", "ELDEN RING", "PC", (176, 141, 87), (25, 20, 14)),
    ("hollow_knight.png", "HOLLOW KNIGHT", "NINTENDO SWITCH", (88, 120, 196), (12, 16, 36)),
    ("minecraft.png", "MINECRAFT", "PC", (94, 170, 74), (24, 52, 20)),
    ("mario_kart_8.png", "MARIO KART 8 DELUXE", "NINTENDO SWITCH", (230, 60, 50), (70, 10, 20)),
    ("forza_horizon_5.png", "FORZA HORIZON 5", "XBOX SERIES X", (255, 120, 40), (60, 20, 70)),
    ("gran_turismo_7.png", "GRAN TURISMO 7", "PLAYSTATION 5", (40, 160, 220), (8, 24, 54)),
    ("hades_2.png", "HADES II", "PC", (190, 60, 200), (30, 8, 30)),
]


def fuente(nombre, tam):
    return ImageFont.truetype(str(FUENTES / nombre), tam)


def degradado(color_arriba, color_abajo):
    img = Image.new("RGB", (ANCHO, ALTO))
    d = ImageDraw.Draw(img)
    for y in range(ALTO):
        t = y / (ALTO - 1)
        c = tuple(int(a + (b - a) * t) for a, b in zip(color_arriba, color_abajo))
        d.line([(0, y), (ANCHO, y)], fill=c)
    return img


def partir(texto, f, ancho_max, d):
    lineas, actual = [], ""
    for palabra in texto.split():
        prueba = (actual + " " + palabra).strip()
        if d.textlength(prueba, font=f) <= ancho_max:
            actual = prueba
        else:
            lineas.append(actual)
            actual = palabra
    lineas.append(actual)
    return lineas


def caratula(archivo, titulo, plataforma, color, oscuro):
    img = degradado(color, oscuro)
    # Círculo de luz decorativo detrás del título
    brillo = Image.new("L", (ANCHO, ALTO), 0)
    ImageDraw.Draw(brillo).ellipse((80, 120, 520, 560), fill=110)
    brillo = brillo.filter(ImageFilter.GaussianBlur(70))
    img = Image.composite(Image.new("RGB", img.size, (255, 255, 255)), img, brillo.point(lambda v: v // 3))
    d = ImageDraw.Draw(img)
    d.rectangle((18, 18, ANCHO - 19, ALTO - 19), outline=(255, 255, 255), width=3)

    f = fuente("segoeuib.ttf", 74)
    lineas = partir(titulo, f, ANCHO - 100, d)
    while len(lineas) > 3:
        f = fuente("segoeuib.ttf", f.size - 8)
        lineas = partir(titulo, f, ANCHO - 100, d)
    alto_linea = f.size + 12
    y = 330 - alto_linea * len(lineas) // 2
    for linea in lineas:
        w = d.textlength(linea, font=f)
        d.text(((ANCHO - w) / 2 + 4, y + 4), linea, font=f, fill=(0, 0, 0))
        d.text(((ANCHO - w) / 2, y), linea, font=f, fill=(255, 255, 255))
        y += alto_linea

    # Franja inferior con la plataforma
    d.rectangle((0, ALTO - 120, ANCHO, ALTO - 40), fill=(0, 0, 0))
    fp = fuente("segoeuib.ttf", 34)
    w = d.textlength(plataforma, font=fp)
    d.text(((ANCHO - w) / 2, ALTO - 102), plataforma, font=fp, fill=color)
    fn = fuente("segoeui.ttf", 20)
    nota = "Carátula provisional"
    w = d.textlength(nota, font=fn)
    d.text(((ANCHO - w) / 2, ALTO - 34), nota, font=fn, fill=(230, 230, 230))
    img.save(CARATULAS / archivo, optimize=True)


def sin_caratula():
    img = degradado((44, 44, 66), (22, 22, 37))
    d = ImageDraw.Draw(img)
    d.rectangle((18, 18, ANCHO - 19, ALTO - 19), outline=(63, 63, 90), width=4)
    # Icono de mando sencillo
    d.rounded_rectangle((170, 250, 430, 400), radius=70, outline=(0, 229, 255), width=10)
    d.line((225, 325, 275, 325), fill=(0, 229, 255), width=10)
    d.line((250, 300, 250, 350), fill=(0, 229, 255), width=10)
    d.ellipse((335, 300, 355, 320), fill=(0, 229, 255))
    d.ellipse((365, 330, 385, 350), fill=(0, 229, 255))
    f = fuente("segoeuib.ttf", 56)
    for texto, y in (("SIN", 470), ("CARÁTULA", 535)):
        w = d.textlength(texto, font=f)
        d.text(((ANCHO - w) / 2, y), texto, font=f, fill=(160, 174, 192))
    SIN_CARATULA.parent.mkdir(parents=True, exist_ok=True)
    img.save(SIN_CARATULA, optimize=True)


def iconos_toolbox():
    """Iconos de TarjetaJuego para el Cuadro de herramientas (64x64 y 16x16)."""
    for nombre, lado in (("TarjetaJuego.Icon.png", 64), ("TarjetaJuego.SmallIcon.png", 16)):
        e = lado / 64
        img = Image.new("RGBA", (lado, lado), (0, 0, 0, 0))
        d = ImageDraw.Draw(img)
        d.rounded_rectangle((10 * e, 2 * e, 54 * e, 62 * e), radius=max(1, 6 * e),
                            fill=(22, 22, 37), outline=(0, 229, 255), width=max(1, round(3 * e)))
        d.rectangle((15 * e, 8 * e, 49 * e, 36 * e), fill=(88, 120, 196))
        d.rectangle((15 * e, 40 * e, 42 * e, 44 * e), fill=(255, 255, 255))
        d.rounded_rectangle((15 * e, 50 * e, 49 * e, 57 * e), radius=max(1, 2 * e), fill=(0, 229, 255))
        img.save(SIN_CARATULA.parent / nombre)


if __name__ == "__main__":
    CARATULAS.mkdir(parents=True, exist_ok=True)
    for juego in JUEGOS:
        caratula(*juego)
    sin_caratula()
    iconos_toolbox()
    print("Carátulas generadas en", CARATULAS)
