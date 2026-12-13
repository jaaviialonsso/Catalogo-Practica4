"""
Rellena el Plan de Pruebas de la Práctica 4 con los resultados reales (evidencias/resultados.json):
estado de TC 01–TC 10, filas nuevas TC 11–TC 12 (regresión del login de la Práctica 3) y una
columna con la evidencia de cada caso. Mantiene el formato de la hoja original.

Uso: python tools/GeneradorEvidencias/rellenar_plan.py
"""
import json
from copy import copy
from pathlib import Path

from openpyxl import load_workbook
from openpyxl.styles import Alignment, Font

RAIZ = Path(__file__).resolve().parents[2]
ORIGEN = Path(__file__).with_name("plan_de_pruebas.xlsx")
SALIDA = RAIZ / "evidencias" / "Plan_de_Pruebas_Práctica_4_ejecutado.xlsx"

NUEVOS = {
    "TC 11": ("Regresión (P3)", "TC 11. Regresión: login correcto"),
    "TC 12": (None, "TC 12. Regresión: login incorrecto"),
}


def copiar_estilo(origen, destino):
    destino.font = copy(origen.font)
    destino.fill = copy(origen.fill)
    destino.border = copy(origen.border)
    destino.alignment = copy(origen.alignment)
    destino.number_format = origen.number_format


def main():
    resultados = json.loads((RAIZ / "evidencias" / "resultados.json").read_text(encoding="utf-8"))
    casos = {c["id"]: c for c in resultados["casos"]}

    libro = load_workbook(ORIGEN)
    hoja = libro["Plan de Pruebas"]
    nota = hoja["A12"].value
    hoja["A12"].value = None

    # Filas nuevas TC 11 y TC 12 con el formato de la fila TC 10
    for fila, tc in ((12, "TC 11"), (13, "TC 12")):
        bloque, titulo = NUEVOS[tc]
        for col in range(1, 7):
            copiar_estilo(hoja.cell(11, col), hoja.cell(fila, col))
        hoja.row_dimensions[fila].height = hoja.row_dimensions[11].height
        caso = casos[tc]
        hoja.cell(fila, 1).value = bloque
        hoja.cell(fila, 2).value = int(tc.split()[1])
        hoja.cell(fila, 3).value = titulo
        hoja.cell(fila, 4).value = caso["descripcion"]
        hoja.cell(fila, 5).value = caso["resultadoEsperado"]

    hoja["A15"].value = nota
    copiar_estilo(hoja["A12"], hoja["A15"])
    hoja["A15"].font = Font(italic=True, size=9)
    hoja["A15"].alignment = Alignment(wrap_text=False)

    # Columna nueva: evidencia (figuras del documento de evidencias)
    cabecera = hoja.cell(1, 7)
    copiar_estilo(hoja.cell(1, 6), cabecera)
    cabecera.value = "Evidencia"
    hoja.column_dimensions["G"].width = 46

    for fila in range(2, 14):
        tc = f"TC {hoja.cell(fila, 2).value:02d}"
        caso = casos[tc]
        estado = hoja.cell(fila, 6)
        estado.value = caso["estado"]
        estado.font = Font(bold=True, color="008A3E" if caso["estado"] == "OK" else "C00000")
        evidencia = hoja.cell(fila, 7)
        copiar_estilo(hoja.cell(fila, 5), evidencia)
        evidencia.value = ", ".join(c["archivo"] for c in caso["capturas"])
        evidencia.alignment = Alignment(wrap_text=True, vertical="center")

    SALIDA.parent.mkdir(exist_ok=True)
    libro.save(SALIDA)
    print(f"Plan de Pruebas ejecutado: {SALIDA}")


if __name__ == "__main__":
    main()
