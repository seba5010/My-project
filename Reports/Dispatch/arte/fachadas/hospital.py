# Hospital San Juan de Dios de Vicuña (EXT-01, Arturo Prat 490)
# Reconstruido fielmente a partir de las 6 capturas reales de Google Maps / Street View (abr 2019 y abr 2025).
# Ver _Drop_Archive/ReferenciasLocales/78_Hospital_San_Juan_de_Dios/FICHA.md
#
# Distribución exacta de izquierda a derecha (224x104, 1 solo piso):
#   - Techo continuo a dos aguas de planchas onduladas crema/beige + tapacán burdeo oscuro a una sola altura
#   - 2 sombreretes de ventilación cortos y anchos color crema (no chimeneas altas)
#   - Izquierda: muro blanco, 1 ventanal + tragaluz, cartel informativo, JUEGOS INFANTILES (verde/amarillo,
#     techo piramidal rojo, arco rojo, resbalín azul) y basurero verde en poste amarillo
#   - Centro: marquesina horizontal ancha/baja de acero negro con borde zigzag blanco plegado, tubos
#     fluorescentes, sombra profunda, doble puerta + ventanales de aluminio, rampa gris oscuro con barandas negras
#   - Derecha centro: placa burdeo '591', MURO BLANCO LIMPIO detrás del letrero de 2 tablones madera miel
#     ('HOSPITAL' / 'SAN JUAN'), 2 mástiles blancos con base cuadrada y 1 tragaluz alto entre ambos
#   - Extremo derecho / rincón en L: ventanal con rampa y doble baranda negra, puerta secundaria de aluminio,
#     ESTATUA DE SAN JUAN DE DIOS despejada sobre pedestal gris/celeste con bicicleteros azules ovalados
import sys, math, random
sys.path.insert(0, 'Reports/Dispatch/arte/fachadas')
from barrio import *

TECHO_H = ['fbf6ea', 'efe6d2', 'dfd4bc', 'c8ba9f', 'ae9f84', '8f8066']
BUR_H   = ['8c3835', '6a2625', '4f1b1a', '381212', '240a0a']
MARQ_H  = ['ffffff', 'f4efe4', 'ddd5c5', 'beb5a2', '9a907d']
HIERRO  = ['444a52', '2b3036', '1c2026', '121519', '090b0e']
MAD_H   = ['c89358', 'a87440', '88592e', '633e1e', '422813']
PAST_H  = ['84be56', '5ea040', '3f7c30', '2a5924', '1b3d18']
RAMPA_H = ['8c9298', '6d7379', '545a60', '3f454b']
BICI_AZ = ['5ca8ea', '2e7bc4', '1e5b96', '133d68']
J_VER   = ['78c85a', '4ca23c', '317628', '1e4f1a']
J_AMA   = ['ffe26a', 'f2be32', 'c9921c', '8f6210']
J_ROJ   = ['ff7866', 'e03e2f', 'b0261e', '7a1814']
J_AZU   = ['6ab8f5', '3588d8', '205fa0', '143d6b']

def techo_continuo(f, x0, y0, x1, y1):
    """Techo largo continuo a dos aguas de planchas onduladas crema/beige envejecido."""
    f.R(x0, y0, x1, y0, TECHO_H[0])
    f.R(x0, y0 + 1, x1, y0 + 1, TECHO_H[2])
    for y in range(y0 + 2, y1 + 1):
        t = (y - y0) / max(1, (y1 - y0))
        for x in range(x0, x1 + 1):
            rib = x % 3
            rib_off = -0.14 if rib == 0 else (0.04 if rib == 1 else 0.16)
            grad = 0.06 + 0.50 * t + 0.06 * ((x - x0) / max(1, x1 - x0)) + rib_off + r(0.025)
            f.px(x, y, ramp(TECHO_H, grad))

def sombrerete(f, cx, y_top, y_base):
    """Sombrerete de ventilación corto y ancho color crema (como en la foto abr 2019)."""
    # Sombra suave a la derecha sobre el techo
    for y in range(y_top + 2, y_base + 1):
        f.mul(cx + 4, y, 0.78)
        f.mul(cx + 5, y, 0.88)
    # Tallo corto
    for y in range(y_top + 3, y_base + 1):
        for i, col in enumerate(['f8f4e8', 'e6dfd0', 'c9c0ae', 'a39a88', '7e7666']):
            f.px(cx - 2 + i, y, col)
    # Base triangular/cónica sobre las planchas
    f.R(cx - 3, y_base - 1, cx + 3, y_base, 'c8c0ae')
    f.R(cx - 4, y_base, cx + 4, y_base, '8f8776')
    f.R(cx - 3, y_base - 1, cx + 2, y_base - 1, 'f4efe2')
    # Cabeza ancha tipo hongo/tambor crema
    f.R(cx - 4, y_top, cx + 4, y_top, 'ffffff')
    f.R(cx - 5, y_top + 1, cx + 5, y_top + 2, 'ebe5d6')
    f.R(cx - 4, y_top + 1, cx + 1, y_top + 1, 'fcfaf2')
    f.R(cx + 2, y_top + 1, cx + 5, y_top + 2, 'b4ac9a')
    f.R(cx - 4, y_top + 3, cx + 4, y_top + 3, '70695c')

def tragaluz(f, x0, y0, x1, y1):
    """Ventana horizontal angosta alta (tragaluz/celosía) bajo el alero."""
    f.R(x0 - 1, y0 - 1, x1 + 1, y1 + 1, ALU[2])
    f.R(x0 - 1, y0 - 1, x1 + 1, y0 - 1, ALU[0])
    f.R(x0 - 1, y1 + 1, x1 + 1, y1 + 1, ALU[4])
    f.vidrio(x0, y0, x1, y1, 0.14, 0)
    for x in range(x0 + 5, x1, 6):
        f.R(x, y0, x, y1, GRF[2])

def ventana_hosp(f, x0, y0, x1, y1, hojas=4, papeles=False):
    """Ventanal ancho de aluminio con paños oscuros, reflejo sutil y opción de recortes blancos."""
    f.R(x0 - 1, y0 - 1, x1 + 1, y1 + 1, ALU[2])
    f.R(x0 - 1, y0 - 1, x1 + 1, y0 - 1, ALU[0])
    f.R(x1 + 1, y0 - 1, x1 + 1, y1 + 1, ALU[4])
    f.vidrio(x0, y0, x1, y1, 0.14, 0)
    for h in range(hojas):
        a = x0 + round((x1 - x0 + 1) * h / hojas)
        b = x0 + round((x1 - x0 + 1) * (h + 1) / hojas) - 1
        if h:
            f.R(a, y0, a, y1, ALU[1])
        # Reflejo fino diagonal
        for k in range(min(b - a - 1, y1 - y0 - 4)):
            if k % 6 < 3:
                f.P[b - 1 - k, y0 + 1 + k] = c('c2deea')
        if papeles and h in (0, 2):
            f.R(a + 1, y0 + 6 + (h % 2) * 3, a + 3, y0 + 10 + (h % 2) * 2, 'fafaf4')
    # Travesaño horizontal superior
    my = y0 + (y1 - y0) // 3
    f.R(x0, my, x1, my, ALU[1])
    f.R(x0, my + 1, x1, my + 1, ALU[4])
    # Alféizar claro con sombra
    f.R(x0 - 2, y1 + 2, x1 + 2, y1 + 2, 'ffffff')
    f.R(x0 - 2, y1 + 3, x1 + 2, y1 + 3, 'a39c8f')
    for x in range(x0 - 1, x1 + 2):
        f.mul(x, y1 + 4, 0.82)

def juegos_infantiles(f, B):
    """Juegos infantiles reales del frontis izquierdo (foto abr 2019): verde/amarillo, techo rojo, arco rojo y resbalín azul."""
    # Postes metálicos verdes
    for px in (12, 23, 31, 41):
        f.R(px, 60 if px in (12, 23) else 66, px + 1, B, J_VER[1])
        f.R(px, 60 if px in (12, 23) else 66, px, B, J_VER[0])
        f.R(px + 1, 60 if px in (12, 23) else 66, px + 1, B, J_VER[3])
    # Plataforma amarilla y barandas amarillas
    f.R(12, 76, 32, 77, J_AMA[1])
    f.R(12, 76, 32, 76, J_AMA[0])
    f.R(12, 70, 23, 70, J_AMA[0])
    for rx in (15, 18, 21, 26, 29):
        f.R(rx, 70, rx, 75, J_AMA[2])
    # Barras superiores de pasamanos
    f.R(23, 66, 41, 67, J_AMA[1])
    f.R(23, 66, 41, 66, J_AMA[0])
    # Columpio sencillo bajo el arco derecho
    f.R(35, 67, 35, 84, J_AMA[3])
    f.R(39, 67, 39, 84, J_AMA[3])
    f.R(34, 84, 40, 85, J_ROJ[1])
    # Techo piramidal rojo sobre la torre izquierda
    cx = 17.5
    for row in range(8):
        half = row + 1
        y = 53 + row
        x0 = max(0, int(cx - half))
        x1 = min(f.W - 1, int(cx + half))
        for x in range(x0, x1 + 1):
            t = 0.08 + 0.55 * ((x - x0) / max(1, x1 - x0)) + 0.12 * (row / 8)
            f.px(x, y, ramp(J_ROJ, t))
        f.px(x0, y, J_ROJ[0])
        f.px(x1, y, J_ROJ[3])
    f.R(10, 61, 25, 61, J_ROJ[3])
    # Arco rojo derecho (muy característico de la foto abr 2019)
    for ang in range(0, 181, 6):
        rad = math.radians(ang)
        ax = round(36 + math.cos(rad) * 5)
        ay = round(66 - math.sin(rad) * 5)
        f.R(ax, ay, ax + 1, ay + 1, J_ROJ[1])
        f.px(ax, ay, J_ROJ[0])
    # Resbalín azul diagonal al frente
    for k in range(17):
        sx = 17 + k // 2
        sy = 77 + k
        if sy <= B + 1:
            f.R(sx, sy, sx + 5, sy, J_AZU[1])
            f.px(sx, sy, J_AZU[0])
            f.px(sx + 1, sy, J_AZU[0])
            f.px(sx + 5, sy, J_AZU[3])
    # Baranda/borde inferior del resbalín
    f.R(25, B, 31, B + 1, J_AZU[2])

def basurero_verde(f, x, B):
    """Basurero metálico verde típico de Vicuña sobre poste."""
    f.R(x + 2, B - 9, x + 3, B + 1, J_AMA[2])
    f.R(x + 2, B - 9, x + 2, B + 1, J_AMA[0])
    f.G(x, B - 16, x + 5, B - 9, ['6ea858', '458038', '2d5e26', '1c3f18'], 0.15, 0.4, 0.35, 0.03)
    f.R(x, B - 16, x + 5, B - 16, '9ad078')
    f.R(x + 1, B - 14, x + 4, B - 13, '1d261a')  # boca oscura del basurero

def hospital():
    W, H = 224, 104
    f = Fa(W, H, 702)
    B = 94

    # 1. Árboles altos de fondo tras el edificio (como en las fotos abr 2019 y abr 2025)
    copa(f, 22, 16, 18, 12, ks=('9ab870', '6f904c', '4a6a34', '2f4a24', '1b2f18'), seed=701)
    palma(f, 206, 7, 30)

    # 2. Muro frontal largo de 1 SOLO PISO (estuco liso blanco hueso / crema muy claro)
    f.muro(2, 31, W - 3, B, P0, W // 11)
    # Sombra vertical muy sutil del rincón en "L" derecho (desde x=182)
    for y in range(31, B + 1):
        f.mul(183, y, 0.90)
        f.mul(184, y, 0.95)
    # Sobrecimiento angosto gris cemento
    f.G(2, B - 3, W - 3, B, GRC, 0.25, 0.45, 0.30, 0.02)
    f.R(2, B - 4, W - 3, B - 4, GRC[0])

    # 3. Techo continuo inclinado a dos aguas (crema/beige ondulado) + tapacán burdeo a UNA sola altura
    techo_continuo(f, 0, 15, W - 1, 29)
    # 2 sombreretes cortos y anchos (exactos a la foto abr 2019)
    sombrerete(f, 38, 8, 16)
    sombrerete(f, 114, 8, 16)
    # Tapacán / fascia burdeo oscuro continuo
    f.viga(0, 29, W - 1, 33, BUR_H)
    f.sombra(2, W - 3, 34, 4, 0.68)
    # Bajadas de lluvia blancas discretas en los extremos
    for bx in (4, W - 6):
        f.R(bx, 33, bx + 1, B - 1, 'f4f2ec')
        f.R(bx + 2, 33, bx + 2, B - 1, 'b8b2a6')

    # 4. Ala izquierda (muro blanco limpio + 1 ventanal + 1 tragaluz + cartel informativo blanco)
    ventana_hosp(f, 10, 48, 36, 68, hojas=4)
    tragaluz(f, 41, 45, 55, 49)
    # Pequeño cartel informativo blanco junto a la entrada izquierda (visible en foto abr 2019)
    f.R(45, 54, 54, 62, 'dcd7cc')
    f.R(46, 55, 53, 61, 'fafaf6')
    f.R(47, 56, 50, 57, '68a86a')
    f.R(47, 59, 52, 60, 'd0684a')

    # 5. Entrada principal al centro (marquesina horizontal baja de acero negro + zigzag blanco)
    # Sombra profunda del porche bajo la marquesina
    f.R(59, 49, 111, B, '24292e')
    # Puertas y ventanales vidriados de aluminio plateado dentro de la sombra
    f.R(61, 52, 109, B, ALU[2])
    f.R(62, 53, 108, B, '1e262e')
    # Paneles fijos laterales de piso a techo
    f.vidrio(63, 54, 74, B - 2, 0.18, 0)
    f.vidrio(96, 54, 107, B - 2, 0.18, 0)
    for mx in (68, 101):
        f.R(mx, 54, mx, B - 2, ALU[1])
    for my in (66, 80):
        f.R(63, my, 74, my, ALU[1])
        f.R(96, my, 107, my, ALU[1])
    # Doble puerta vidriada central de aluminio
    f.R(75, 54, 95, B - 1, ALU[0])
    f.R(76, 55, 94, B - 1, ALU[3])
    f.vidrio(77, 56, 84, B - 3, 0.22, 0)
    f.vidrio(86, 56, 93, B - 3, 0.22, 0)
    f.R(85, 55, 85, B - 1, ALU[0])
    # Manillas blancas/plateadas y carteles chicos en puertas
    f.R(83, 73, 83, 79, 'f8fafc')
    f.R(87, 73, 87, 79, 'f8fafc')
    f.R(79, 64, 81, 66, 'eef6e8')
    f.R(89, 64, 91, 66, 'eef6e8')

    # Marquesina horizontal blanca/crema plegada en zigzag (acordeón)
    for x in range(56, 115):
        fold = (x - 56) % 6
        if fold < 3:
            c_face = MARQ_H[0] if fold < 2 else MARQ_H[1]
            dy = fold
        else:
            c_face = MARQ_H[2] if fold < 5 else MARQ_H[3]
            dy = 5 - fold
        f.R(x, 42, x, 46, c_face)
        f.px(x, 41, 'ffffff' if fold < 3 else MARQ_H[1])
        f.px(x, 47 + (dy // 2), MARQ_H[4])
    # Viga frontal negra delgada + tubos fluorescentes bajo el techo
    f.R(56, 48, 114, 50, HIERRO[2])
    f.R(56, 48, 114, 48, HIERRO[0])
    for fx in (66, 82, 98):
        f.R(fx, 50, fx + 7, 50, 'fffdf0')
        f.LUZ |= {(tx, 50) for tx in range(fx, fx + 8)}
    # Columnas metálicas delgadas negras
    for px in (58, 74, 96, 112):
        f.R(px, 50, px + 1, B, HIERRO[2])
        f.R(px, 50, px, B, HIERRO[0])
    # Rampa central baja de baldosas gris oscuro con barandas negras finas
    f.G(68, B - 1, 102, B + 2, RAMPA_H, 0.15, 0.45, 0.25, 0.03)
    for rx in (73, 97):
        f.R(rx, B - 10, rx, B, HIERRO[1])
    for k in range(5):
        f.px(73 - k, B - 9 + (k // 2), HIERRO[0])
        f.px(97 + k, B - 9 + (k // 2), HIERRO[0])

    # 6. Derecha de la entrada: placa burdeo '591' + MURO BLANCO LIMPIO + tragaluz alto entre mástiles
    f.R(115, 51, 120, 55, BUR_H[1])
    f.R(116, 52, 119, 54, 'fff8ec')
    f.px(117, 53, BUR_H[2])
    # Tragaluz horizontal alto entre los dos mástiles (EXACTO a Street View abr 2025)
    tragaluz(f, 139, 46, 157, 50)

    # 7. Ala derecha / rincón en "L" (ventanal + rampa doble baranda negra + puerta secundaria + estatua + bicicleteros)
    ventana_hosp(f, 163, 49, 181, 69, hojas=4, papeles=True)
    # Rampa de concreto con doble baranda metálica negra delante del ventanal derecho (abr 2025)
    f.G(161, B - 4, 183, B, GRC, 0.18, 0.40, 0.25, 0.02)
    for rx in (162, 172, 182):
        f.R(rx, B - 14, rx, B, HIERRO[2])
    for k in range(21):
        ry = B - 13 + (k // 6)
        f.px(162 + k, ry, HIERRO[1])
        f.px(162 + k, ry + 4, HIERRO[2])

    # Puerta vidriada secundaria de aluminio (rincón en "L", foto abr 2019 steps/33)
    f.R(185, 56, 198, B, ALU[2])
    f.vidrio(187, 58, 196, B - 2, 0.20, 0)
    f.R(191, 58, 191, B - 2, ALU[1])
    f.R(193, 76, 193, 81, 'f8fafc')

    # Pequeño cartel verde en el muro junto a la puerta (como en foto steps/33)
    f.R(199, 64, 202, 67, '3a8a52')
    f.px(200, 65, 'ffffff')

    # ESTATUA DE SAN JUAN DE DIOS — 100% DESPEJADA (sin reja delante!)
    f.R(204, B - 3, 212, B, '95adc2')
    f.R(205, B - 11, 211, B - 3, 'bccfe0')
    f.R(204, B - 12, 212, B - 11, 'd8e6f2')
    f.R(211, B - 11, 211, B - 3, '5e758c')
    f.R(204, B - 3, 212, B - 3, 'd8e6f2')
    # Hábito café con cuello blanco
    f.dib(
        "..h..\n"
        ".hHh.\n"
        ".bBb.\n"
        "bBWwb\n"
        "bBBBb\n"
        "bBBBb\n"
        ".bBb.\n"
        ".kBk.\n"
        ".kBk.\n"
        ".kBk.",
        206, B - 22,
        {'h': c('f0c29a'), 'H': c('d49a70'), 'b': c('5a2e22'), 'B': c('7a4132'), 'w': c('f2ece0'), 'W': c('d8cfc0'), 'k': c('3e1e16')}
    )

    # Bicicleteros metálicos azules de aros ovalados a ambos lados de la estatua (foto steps/33)
    for bx in (199, 201, 213, 215, 217, 219):
        f.R(bx, B - 7, bx, B, BICI_AZ[1])
        f.R(bx + 1, B - 7, bx + 1, B, BICI_AZ[2])
        f.px(bx, B - 8, BICI_AZ[0])
    f.R(213, B - 7, 220, B - 7, BICI_AZ[0])

    # 8. Paños de pasto y mobiliario frontal
    # Pasto izquierdo bajo juegos infantiles
    for y in range(B - 2, B + 2):
        for x in range(4, 54):
            f.px(x, y, ramp(PAST_H, 0.25 + 0.45 * ((x * 3 + y * 5) % 4) / 3 + r(0.10)))
    # Juegos infantiles icónicos del frontis izquierdo
    juegos_infantiles(f, B)
    basurero_verde(f, 45, B)

    # Paño de pasto derecho bajo el letrero de madera y mástiles
    for y in range(B - 2, B + 2):
        for x in range(114, 159):
            f.px(x, y, ramp(PAST_H, 0.22 + 0.48 * ((x * 5 + y * 3) % 4) / 3 + r(0.10)))

    # 2 mástiles blancos con bases cuadradas de concreto (detrás del borde derecho del letrero)
    for mx in (148, 157):
        f.R(mx - 2, B - 2, mx + 2, B + 1, GRC[2])
        f.R(mx - 2, B - 2, mx + 2, B - 2, 'ffffff')
        f.R(mx, 36, mx, B - 3, 'f6f8fa')
        f.px(mx, 35, 'ffd95a')

    # Letrero icónico de 2 tablones horizontales de madera miel sobre 2 postes oscuros (muro BLANCO limpio detrás)
    t1 = 'HOSPITAL'
    t2 = 'SAN JUAN'
    w_sign = max(f.ancho(t1, L3), f.ancho(t2, L3)) + 4
    sx0 = 114
    sx1 = min(145, sx0 + w_sign)
    # Postes metálicos oscuros
    f.R(sx0 + 2, 66, sx0 + 3, B, HIERRO[2])
    f.R(sx1 - 3, 66, sx1 - 2, B, HIERRO[2])
    # Tablón superior
    f.G(sx0, 68, sx1, 74, MAD_H, 0.14, 0.35, 0.30, 0.04)
    f.R(sx0, 68, sx1, 68, 'e0ad70')
    f.R(sx0, 74, sx1, 74, MAD_H[4])
    f.txt(t1, (sx0 + sx1 - f.ancho(t1, L3)) // 2 + 1, 69, '422610', None, L3)
    # Tablón inferior
    f.G(sx0, 76, sx1, 82, MAD_H, 0.16, 0.35, 0.32, 0.04)
    f.R(sx0, 76, sx1, 76, 'e0ad70')
    f.R(sx0, 82, sx1, 82, MAD_H[4])
    f.txt(t2, (sx0 + sx1 - f.ancho(t2, L3)) // 2 + 1, 77, '422610', None, L3)
    sombralet(f, sx0, sx1, 83)

    # Basurero verde en primer plano a la derecha del letrero (foto abr 2019 y abr 2025)
    basurero_verde(f, 141, B)

    # 9. Explanada de pastelones grises/beige + solera amarilla sutil al frente
    fin(f, W, 29, B, (68, 102))
    for x in range(6, 56):
        f.px(x, B + 4, 'e6c34a' if x % 2 == 0 else 'd0ab36')
    for x in range(114, W - 6):
        f.px(x, B + 4, 'e6c34a' if x % 2 == 0 else 'd0ab36')

    return f, [(sx0, 68, sx1, 82)]

if __name__ == '__main__':
    fa, lets = hospital()
    vs = fa.variantes(D + 'facade_hospital_vicuna', lets)
    print('Generadas', len(vs), 'variantes de facade_hospital_vicuna en', D, 'tamaño:', vs[0].size)
