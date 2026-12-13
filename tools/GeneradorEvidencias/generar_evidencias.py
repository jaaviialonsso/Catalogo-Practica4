"""
Genera el documento de evidencias de la Práctica 4 a partir de la plantilla del centro y de los
resultados reales del ejecutor de pruebas (evidencias/resultados.json, capturas y pruebas_unitarias.trx).

Mantiene la portada y el logo de la plantilla, rellena la información general y añade el índice,
el resumen, un apartado por caso de prueba (TC 01 → TC 12) con su tabla y sus figuras, y los anexos.
El índice lo actualiza Word al exportar a PDF (exportar_pdf.ps1).

Uso: python tools/GeneradorEvidencias/generar_evidencias.py
"""
import json
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
from datetime import datetime
from pathlib import Path

from docx import Document
from docx.enum.style import WD_STYLE_TYPE
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_TAB_ALIGNMENT, WD_TAB_LEADER
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor
from PIL import Image

RAIZ = Path(__file__).resolve().parents[2]
PLANTILLA = Path(__file__).with_name("plantilla_evidencias.docx")
EVIDENCIAS = RAIZ / "evidencias"
CAPTURAS = EVIDENCIAS / "capturas"
SALIDA = EVIDENCIAS / "Evidencias_Practica4_Javier_Alonso_Yañez.docx"

AUTOR = "Javier Alonso Yañez"
ANCHO_MAX = Cm(15.0)
ALTO_MAX = Cm(10.5)
GRIS_TEXTO = RGBColor(0x59, 0x59, 0x59)
VERDE = RGBColor(0x00, 0x8A, 0x3E)
ROJO = RGBColor(0xC0, 0x00, 0x00)

BLOQUES = {
    "TC 11": "Regresión (P3)",
    "TC 12": "Regresión (P3)",
}

contador_figuras = 0


# ----------------------------------------------------------------------------- utilidades XML

def sombrear(celda, color_hex):
    tc_pr = celda._tc.get_or_add_tcPr()
    sombra = OxmlElement("w:shd")
    sombra.set(qn("w:val"), "clear")
    sombra.set(qn("w:color"), "auto")
    sombra.set(qn("w:fill"), color_hex)
    tc_pr.append(sombra)


def bordes_tabla(tabla, color="BFBFBF"):
    tbl_pr = tabla._tbl.tblPr
    bordes = OxmlElement("w:tblBorders")
    for lado in ("top", "left", "bottom", "right", "insideH", "insideV"):
        b = OxmlElement(f"w:{lado}")
        b.set(qn("w:val"), "single")
        b.set(qn("w:sz"), "4")
        b.set(qn("w:space"), "0")
        b.set(qn("w:color"), color)
        bordes.append(b)
    tbl_pr.append(bordes)


def margenes_celdas(tabla, arriba=50, izquierda=90):
    tbl_pr = tabla._tbl.tblPr
    mar = OxmlElement("w:tblCellMar")
    for lado, valor in (("top", arriba), ("bottom", arriba), ("left", izquierda), ("right", izquierda)):
        m = OxmlElement(f"w:{lado}")
        m.set(qn("w:w"), str(valor))
        m.set(qn("w:type"), "dxa")
        mar.append(m)
    tbl_pr.append(mar)


def no_partir_fila(fila):
    tr_pr = fila._tr.get_or_add_trPr()
    e = OxmlElement("w:cantSplit")
    tr_pr.append(e)


def repetir_cabecera(fila):
    tr_pr = fila._tr.get_or_add_trPr()
    e = OxmlElement("w:tblHeader")
    tr_pr.append(e)


def campo(parrafo, instruccion, texto_provisional=""):
    """Inserta un campo de Word (PAGE, TOC…) en el párrafo."""
    def run_fld(tipo):
        r = OxmlElement("w:r")
        f = OxmlElement("w:fldChar")
        f.set(qn("w:fldCharType"), tipo)
        r.append(f)
        return r

    parrafo._p.append(run_fld("begin"))
    r = OxmlElement("w:r")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = f" {instruccion} "
    r.append(instr)
    parrafo._p.append(r)
    parrafo._p.append(run_fld("separate"))
    r = OxmlElement("w:r")
    t = OxmlElement("w:t")
    t.text = texto_provisional
    r.append(t)
    parrafo._p.append(r)
    parrafo._p.append(run_fld("end"))


def insertar_antes(referencia, nuevo):
    referencia._p.addprevious(nuevo._p)
    return nuevo


# ----------------------------------------------------------------------------- estilos

def preparar_estilos(doc):
    normal = doc.styles["Normal"]
    normal.paragraph_format.space_after = Pt(6)

    titulo = doc.styles.add_style("Heading 1", WD_STYLE_TYPE.PARAGRAPH)
    titulo.base_style = normal
    titulo.next_paragraph_style = normal
    titulo.font.bold = True
    titulo.font.size = Pt(12)
    titulo.font.color.rgb = RGBColor(0, 0, 0)
    titulo.paragraph_format.space_before = Pt(0)
    titulo.paragraph_format.space_after = Pt(8)
    titulo.paragraph_format.keep_with_next = True
    p_pr = titulo.element.get_or_add_pPr()
    nivel = OxmlElement("w:outlineLvl")
    nivel.set(qn("w:val"), "0")
    p_pr.append(nivel)

    toc = doc.styles.add_style("TOC 1", WD_STYLE_TYPE.PARAGRAPH)
    toc.base_style = normal
    toc.font.size = Pt(11)
    toc.paragraph_format.space_after = Pt(4)
    toc.paragraph_format.tab_stops.add_tab_stop(Cm(15), WD_TAB_ALIGNMENT.RIGHT, WD_TAB_LEADER.DOTS)

    pie = doc.styles.add_style("Pie de figura", WD_STYLE_TYPE.PARAGRAPH)
    pie.base_style = normal
    pie.font.italic = True
    pie.font.size = Pt(9)
    pie.font.color.rgb = GRIS_TEXTO
    pie.paragraph_format.alignment = WD_ALIGN_PARAGRAPH.CENTER
    pie.paragraph_format.space_after = Pt(12)


def pie_de_pagina(doc):
    """Se mantiene el número de página de la plantilla y se añade debajo el nombre del documento."""
    seccion = doc.sections[0]
    seccion.different_first_page_header_footer = True  # la portada no lleva pie
    p = seccion.footer.paragraphs[-1]
    r = p.add_run(f"Evidencias Práctica 4 · Catálogo: interfaz natural y componentes · {AUTOR}")
    r.font.size = Pt(8)
    r.font.color.rgb = GRIS_TEXTO


# ----------------------------------------------------------------------------- contenido

def parrafo(doc, texto="", negrita=False, tam=11, alineacion=None, estilo=None):
    p = doc.add_paragraph(style=estilo)
    if texto:
        r = p.add_run(texto)
        r.bold = negrita
        r.font.size = Pt(tam)
    if alineacion is not None:
        p.alignment = alineacion
    return p


def titulo(doc, texto, salto=True):
    p = doc.add_paragraph(texto, style="Heading 1")
    p.paragraph_format.page_break_before = salto
    return p


def recorte(archivo, caja, nombre):
    """Recorte ampliado de una captura real (sin retocar) para que se lea un detalle."""
    destino = EVIDENCIAS / "capturas" / nombre
    with Image.open(CAPTURAS / archivo) as img:
        img.crop(caja).save(destino)
    return nombre


def figura(doc, archivo, texto_pie):
    global contador_figuras
    ruta = CAPTURAS / archivo
    if not ruta.exists():
        raise FileNotFoundError(f"Falta la captura {ruta}")
    with Image.open(ruta) as img:
        ancho, alto = img.size
    escala = min(ANCHO_MAX / ancho, ALTO_MAX / alto)
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.keep_with_next = True
    p.paragraph_format.space_before = Pt(6)
    p.paragraph_format.space_after = Pt(2)
    p.add_run().add_picture(str(ruta), width=int(ancho * escala), height=int(alto * escala))
    contador_figuras += 1
    doc.add_paragraph(f"Figura {contador_figuras}. {texto_pie}", style="Pie de figura")


def tabla_caso(doc, filas):
    tabla = doc.add_table(rows=0, cols=2)
    tabla.alignment = WD_TABLE_ALIGNMENT.CENTER
    bordes_tabla(tabla)
    margenes_celdas(tabla)
    for etiqueta, valor in filas:
        fila = tabla.add_row()
        no_partir_fila(fila)
        c0, c1 = fila.cells
        c0.width, c1.width = Cm(3.6), Cm(11.4)
        sombrear(c0, "F2F2F2")
        p0 = c0.paragraphs[0]
        r = p0.add_run(etiqueta)
        r.bold = True
        r.font.size = Pt(9.5)
        p0.paragraph_format.space_after = Pt(0)
        if isinstance(valor, list):
            for i, linea in enumerate(valor):
                p = c1.paragraphs[0] if i == 0 else c1.add_paragraph()
                p.paragraph_format.space_after = Pt(1)
                r = p.add_run(f"{i + 1}. {linea}")
                r.font.size = Pt(9.5)
        else:
            p = c1.paragraphs[0]
            p.paragraph_format.space_after = Pt(0)
            r = p.add_run(valor)
            r.font.size = Pt(9.5)
            if etiqueta == "Estado":
                r.bold = True
                r.font.color.rgb = VERDE if valor == "OK" else ROJO
    return tabla


def tabla_resumen(doc, casos):
    tabla = doc.add_table(rows=1, cols=4)
    tabla.alignment = WD_TABLE_ALIGNMENT.CENTER
    bordes_tabla(tabla)
    margenes_celdas(tabla, arriba=30)
    anchos = (Cm(1.6), Cm(8.0), Cm(3.9), Cm(1.5))
    cabecera = tabla.rows[0]
    repetir_cabecera(cabecera)
    for celda, texto, ancho in zip(cabecera.cells, ("TC", "Caso de prueba", "Bloque", "Estado"), anchos):
        celda.width = ancho
        sombrear(celda, "D9E2F3")
        r = celda.paragraphs[0].add_run(texto)
        r.bold = True
        r.font.size = Pt(9.5)
        celda.paragraphs[0].paragraph_format.space_after = Pt(0)
    for caso in casos:
        fila = tabla.add_row()
        no_partir_fila(fila)
        nombre = caso["titulo"].split(". ", 1)[1] if ". " in caso["titulo"] else caso["titulo"]
        valores = (caso["id"], nombre.replace("(*)", "").strip(), bloque(caso), caso["estado"])
        for i, (celda, texto, ancho) in enumerate(zip(fila.cells, valores, anchos)):
            celda.width = ancho
            p = celda.paragraphs[0]
            p.paragraph_format.space_after = Pt(0)
            r = p.add_run(texto)
            r.font.size = Pt(9.5)
            if i == 3:
                p.alignment = WD_ALIGN_PARAGRAPH.CENTER
                r.bold = True
                r.font.color.rgb = VERDE if texto == "OK" else ROJO


def bloque(caso):
    return BLOQUES.get(caso["id"], caso.get("bloque") or "")


def resumen_trx(ruta):
    """Lee el resultado real de dotnet test (formato TRX)."""
    if not ruta.exists():
        return None
    ns = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
    raiz = ET.parse(ruta).getroot()
    contadores = raiz.find(".//t:ResultSummary/t:Counters", ns)
    pruebas = sorted(
        (re.sub(r"^Catalogo\.Tests\.\w+\.", "", r.get("testName")), r.get("outcome"))
        for r in raiz.findall(".//t:Results/t:UnitTestResult", ns))
    return {
        "total": int(contadores.get("total")),
        "superadas": int(contadores.get("passed")),
        "fallidas": int(contadores.get("failed")),
        "pruebas": pruebas,
    }


def datos_video(ruta):
    """Duración y tamaño reales del vídeo (ffprobe, si está disponible)."""
    if not ruta.exists():
        return None
    datos = {"mb": ruta.stat().st_size / 1024 / 1024, "segundos": None, "resolucion": None}
    for ffprobe in ("ffprobe", str(Path.home() / "AppData/Local/Microsoft/WinGet/Links/ffprobe.exe")):
        try:
            salida = subprocess.run(
                [ffprobe, "-v", "error", "-select_streams", "v:0", "-show_entries",
                 "stream=width,height:format=duration", "-of", "json", str(ruta)],
                capture_output=True, text=True, check=True).stdout
            info = json.loads(salida)
            datos["segundos"] = float(info["format"]["duration"])
            datos["resolucion"] = f'{info["streams"][0]["width"]}×{info["streams"][0]["height"]}'
            break
        except (OSError, subprocess.CalledProcessError):
            continue
    return datos


# ----------------------------------------------------------------------------- documento

def generar():
    resultados = json.loads((EVIDENCIAS / "resultados.json").read_text(encoding="utf-8"))
    casos = sorted(resultados["casos"], key=lambda c: c["id"])
    fecha = datetime.strptime(resultados["fecha"], "%Y-%m-%d %H:%M:%S")

    doc = Document(PLANTILLA)
    preparar_estilos(doc)
    pie_de_pagina(doc)

    parrafos = doc.paragraphs
    # Portada: solo se sustituye el número de práctica
    for r in parrafos[4].runs:
        r.text = r.text.replace("XXX", "4")
    if "XXX" in parrafos[4].text:
        texto = parrafos[4].text.replace("XXX", "4")
        for r in parrafos[4].runs[1:]:
            r.text = ""
        parrafos[4].runs[0].text = texto

    info = parrafos[12]
    # Índice en su propia página, antes de «1. Información General»
    p_indice = insertar_antes(info, doc.add_paragraph())
    p_indice.paragraph_format.page_break_before = True
    r = p_indice.add_run("Índice")
    r.bold = True
    r.font.size = Pt(14)
    p_toc = insertar_antes(info, doc.add_paragraph())
    campo(p_toc, 'TOC \\o "1-1" \\h \\z \\u', "(Índice: se actualiza al abrir el documento en Word)")

    info.style = doc.styles["Heading 1"]
    info.paragraph_format.page_break_before = True

    def completar(p, valor, reemplazar=None):
        if reemplazar:
            for r in p.runs:
                r.text = r.text.replace(reemplazar, "")
        if p.runs:
            p.runs[-1].text = p.runs[-1].text.rstrip() + " "
        r = p.add_run(valor)
        r.font.size = Pt(12)

    completar(parrafos[13], "Practica1_PortalVideojuegos · Portal Gamer (Catálogo: interfaz natural y componentes)")
    completar(parrafos[14], "Catálogo de videojuegos: interfaz natural por voz, componente TarjetaJuego y carrito de la compra "
                            "(con la regresión del inicio de sesión de la Práctica 3)", reemplazar="Página de Inicio de Sesión")
    completar(parrafos[15], AUTOR)
    completar(parrafos[16], fecha.strftime("%d/%m/%Y"))
    completar(parrafos[17], "Desarrollo (" + resultados["entorno"].replace("Desarrollo · ", "") + ", WPF)",
              reemplazar="Producción / Desarrollo / QA")
    detalle = parrafos[18]
    detalle.style = doc.styles["Heading 1"]
    detalle.paragraph_format.page_break_before = False
    detalle.paragraph_format.space_before = Pt(12)

    # Se quitan los párrafos vacíos del final de la plantilla y se sigue escribiendo
    for p in parrafos[19:]:
        if not p.text.strip():
            p._p.getparent().remove(p._p)

    ok = sum(1 for c in casos if c["estado"] == "OK")
    parrafo(doc,
            "Antes de cada ejecución se carga database.sql desde cero (tablas Usuarios y Juegos con 8 juegos) y se "
            "compila la solución en Release. Un ejecutor automático (tools/EjecutorPruebas, con UI Automation) maneja "
            "la aplicación real como lo haría un usuario, lee los valores de la propia interfaz, los compara con MySQL "
            "y captura solo la ventana de la aplicación. Ninguna captura está retocada.")
    parrafo(doc, f"Resultado: {ok} de {len(casos)} casos del Plan de Pruebas en estado OK.", negrita=True)
    tabla_resumen(doc, casos)
    p = parrafo(doc, "")
    p.paragraph_format.space_before = Pt(10)
    r = p.add_run("Cómo se ha probado la voz. ")
    r.bold = True
    p.add_run(resultados["modoVoz"])

    # Casos de prueba
    for caso in casos:
        titulo(doc, caso["titulo"].replace("(*)", "").strip())
        tabla_caso(doc, [
            ("Bloque", bloque(caso)),
            ("Descripción", caso["descripcion"]),
            ("Pasos realizados", caso["pasos"]),
            ("Resultado esperado", caso["resultadoEsperado"]),
            ("Resultado obtenido", caso["resultadoObtenido"]),
            ("Estado", caso["estado"]),
        ])
        for captura in caso["capturas"]:
            figura(doc, captura["archivo"], f'{caso["id"]}. {captura["pie"]}')

    # Anexos
    titulo(doc, "Anexo A. TarjetaJuego en el Cuadro de herramientas")
    parrafo(doc,
            "La TarjetaJuego está en la biblioteca de controles Catalogo.Componentes. Al abrir la solución en Visual "
            "Studio y el diseñador XAML de la Home, el Cuadro de herramientas muestra la pestaña «Controles de "
            "Catalogo.Componentes» con el componente y su icono propio. La captura es de Visual Studio Community 2026 "
            "con el Cuadro de herramientas filtrado por «TarjetaJuego».")
    figura(doc, "Componente_toolbox.png", "La TarjetaJuego en el Cuadro de herramientas de Visual Studio")
    figura(doc, recorte("Componente_toolbox.png", (0, 0, 1120, 330), "Componente_toolbox_detalle.png"),
           "Detalle ampliado de la figura anterior: pestaña «Controles de Catalogo.Componentes» con la TarjetaJuego y su icono")

    unitarias = resumen_trx(EVIDENCIAS / "pruebas_unitarias.trx")
    if unitarias:
        titulo(doc, "Anexo B. Pruebas unitarias del carrito")
        parrafo(doc,
                f"El proyecto Catalogo.Tests (xUnit) prueba la lógica del carrito y del componente sin interfaz. "
                f"Resultado de dotnet test: {unitarias['superadas']} de {unitarias['total']} pruebas superadas, "
                f"{unitarias['fallidas']} con error.")
        tabla = doc.add_table(rows=1, cols=2)
        tabla.alignment = WD_TABLE_ALIGNMENT.CENTER
        bordes_tabla(tabla)
        margenes_celdas(tabla, arriba=20)
        for celda, texto, ancho in zip(tabla.rows[0].cells, ("Prueba", "Resultado"), (Cm(12.0), Cm(3.0))):
            celda.width = ancho
            sombrear(celda, "D9E2F3")
            r = celda.paragraphs[0].add_run(texto)
            r.bold = True
            r.font.size = Pt(9)
            celda.paragraphs[0].paragraph_format.space_after = Pt(0)
        for nombre, resultado in unitarias["pruebas"]:
            fila = tabla.add_row()
            for celda, texto, ancho in zip(fila.cells, (nombre, "Superada" if resultado == "Passed" else resultado),
                                           (Cm(12.0), Cm(3.0))):
                celda.width = ancho
                p = celda.paragraphs[0]
                p.paragraph_format.space_after = Pt(0)
                r = p.add_run(texto)
                r.font.size = Pt(9)
                if texto == "Superada":
                    r.font.color.rgb = VERDE

    video = datos_video(EVIDENCIAS / "Video_interfaz_natural.mp4")
    if video:
        titulo(doc, "Anexo C. Vídeo de la interfaz natural")
        duracion = f"{video['segundos']:.0f} s" if video["segundos"] else "—"
        parrafo(doc,
                f"Se entrega el vídeo Video_interfaz_natural.mp4 ({duracion}, {video['resolucion'] or ''}, H.264 con audio, "
                f"{video['mb']:.1f} MB). Es una grabación de la ventana real de la aplicación con el sonido del equipo: se oyen "
                "las órdenes y las respuestas habladas de la aplicación. Contenido:")
        for linea in (
                "«ayuda»: muestra las órdenes disponibles y las resume en voz alta.",
                "TC 01 · «siguiente juego»: la barra de estado indica lo reconocido y la confianza.",
                "TC 02 · «añadir al carrito» (dos juegos) y «buscar Gran Turismo siete»: el contador y el total cambian sin teclado ni ratón.",
                "«ver carrito» y «cerrar carrito»: abre y cierra la ventana Carrito.",
                "TC 03 · «qué tiempo hace mañana»: «Interacción no reconocida» y no se ejecuta nada.",
                "«vaciar carrito»: la aplicación sigue funcionando con normalidad."):
            p = doc.add_paragraph(style=None)
            p.paragraph_format.left_indent = Cm(0.6)
            p.paragraph_format.space_after = Pt(2)
            p.add_run("•  " + linea)

    doc.core_properties.author = AUTOR
    doc.core_properties.title = "Documento de evidencias · Práctica 4"
    doc.save(SALIDA)
    print(f"Documento generado: {SALIDA} ({contador_figuras} figuras)")


if __name__ == "__main__":
    sys.exit(generar())
