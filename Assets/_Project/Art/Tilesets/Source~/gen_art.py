"""Генератор пиксель-арта роли 3: тайлсеты и объекты уровней.

Запуск из корня проекта:  python Assets/_Project/Art/Tilesets/Source~/gen_art.py
Папка Source~ не видна Unity (имя кончается на ~), поэтому скрипт не попадает в игру.

Правила из docs/GDD.md, раздел «Арт-гайд»:
- только 28 цветов палитры, без полупрозрачных пикселей;
- тайл 16x16, у тайлов земли нет контура;
- у объектов контур 1 px #1B1621, свет сверху-слева, тень снизу-справа;
- дизеринг (шахматка) только для снега.
Случайность с фиксированным seed: при каждом запуске картинки одинаковые.
"""
import os
import math
import random
import struct
import zlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))  # Art/Tilesets
ITEMS = os.path.join(os.path.dirname(ROOT), "Items")                # Art/Items

# ---------- палитра (docs/GDD.md, 28 цветов) ----------
P = {
    "outline": "#1B1621", "shadow": "#3A2F3B",
    "skin": "#E8B796", "skin2": "#C08463",
    "wood": "#7A4E34", "wood2": "#5A3A2A",
    "clay": "#B07A55", "clay2": "#8F5E3F", "sand": "#D8B48A",
    "ochre": "#E0BD6A", "grass": "#C99A4B", "earth": "#8C6A33",
    "green": "#7C8547", "green2": "#545C34",
    "snow": "#F4F6F8", "snow2": "#D6E2EC", "ice": "#A7BCCF", "ice2": "#6F86A0",
    "night": "#2E3A55", "night2": "#1F2740",
    "grey": "#C9C9CF", "grey2": "#8A8A8F", "grey3": "#5E5D66",
    "fire": "#FFE08A", "fire2": "#FF9F3A", "fire3": "#D9462B",
    "red": "#C2302E", "camo": "#6B6B3A",
}


def rgb(name):
    h = P[name].lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)


CLEAR = (0, 0, 0, 0)


# ---------- холст и запись PNG ----------
class Canvas:
    def __init__(self, w, h, fill=CLEAR):
        self.w, self.h = w, h
        self.px = [[fill] * w for _ in range(h)]

    def inside(self, x, y):
        return 0 <= x < self.w and 0 <= y < self.h

    def set(self, x, y, c):
        if self.inside(x, y):
            self.px[y][x] = rgb(c) if isinstance(c, str) else c

    def get(self, x, y):
        return self.px[y][x] if self.inside(x, y) else CLEAR

    def rect(self, x0, y0, x1, y1, c):  # включительно
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.set(x, y, c)

    def ellipse(self, cx, cy, rx, ry, c):
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                if ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2 <= 1.0:
                    self.set(x, y, c)

    def paste(self, other, ox, oy):
        for y in range(other.h):
            for x in range(other.w):
                if other.px[y][x][3]:
                    self.px[oy + y][ox + x] = other.px[y][x]

    def shade(self, base, light, dark):
        """Свет сверху-слева и тень снизу-справа по краю залитой фигуры цвета base."""
        b, li, d = rgb(base), rgb(light), rgb(dark)
        out = [row[:] for row in self.px]
        for y in range(self.h):
            for x in range(self.w):
                if self.px[y][x] != b:
                    continue
                if not self.get(x - 1, y)[3] or not self.get(x, y - 1)[3]:
                    out[y][x] = li
                elif not self.get(x + 1, y)[3] or not self.get(x, y + 1)[3]:
                    out[y][x] = d
        self.px = out

    def outline(self):
        """Контур 1 px снаружи всех непрозрачных пикселей."""
        o = rgb("outline")
        out = [row[:] for row in self.px]
        for y in range(self.h):
            for x in range(self.w):
                if self.px[y][x][3]:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    if self.get(x + dx, y + dy)[3] and self.get(x + dx, y + dy) != o:
                        out[y][x] = o
                        break
        self.px = out

    def save(self, path):
        raw = b"".join(b"\x00" + b"".join(struct.pack("4B", *p) for p in row) for row in self.px)

        def chunk(tag, data):
            c = tag + data
            return struct.pack(">I", len(data)) + c + struct.pack(">I", zlib.crc32(c) & 0xFFFFFFFF)

        png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0))
        png += chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "wb") as f:
            f.write(png)
        print("saved", os.path.relpath(path, os.path.dirname(ROOT)), self.w, "x", self.h)


def sheet(tiles):
    """Тайлы 16x16 в одну строку без отступов (так требует GDD)."""
    s = Canvas(16 * len(tiles), 16)
    for i, t in enumerate(tiles):
        s.paste(t, i * 16, 0)
    return s


def noise_tile(seed, base, specks, density=0.12):
    """Земля: основной цвет и редкие крапинки. Без контура, стыкуется без швов."""
    r = random.Random(seed)
    t = Canvas(16, 16, rgb(base))
    for y in range(16):
        for x in range(16):
            if r.random() < density:
                t.set(x, y, r.choice(specks))
    return t


def blades(t, seed, count, colors, tall=3):
    """Пучки травы: вертикальные штрихи, светлый верх."""
    r = random.Random(seed)
    for _ in range(count):
        x, y = r.randint(1, 14), r.randint(tall, 14)
        h = r.randint(1, tall)
        for k in range(h):
            t.set(x, y - k, colors[0] if k == h - 1 else colors[1])
    return t


# ---------- TS_Steppe_Autumn ----------
def autumn_base(seed):
    """Основа осенней травы. У всех тайлов один тон — иначе на карте видны квадраты."""
    return noise_tile(seed, "grass", ["earth", "earth", "green2", "ochre"], 0.32)


def steppe_autumn():
    """Поздняя осень: трава пожухла — основа тёмная, светлые крапинки редкие."""
    tiles = []
    for i in range(3):  # 3 варианта травы
        t = autumn_base(10 + i)
        blades(t, 20 + i, 3 + i, ["ochre", "green2"])
        tiles.append(t)
    tiles.append(noise_tile(30, "earth", ["clay2", "shadow", "grass"], 0.22))  # земля
    tiles.append(noise_tile(31, "clay", ["clay2", "earth", "sand"], 0.25))     # тропа (разбитая)
    t = autumn_base(32)                                                        # камешки
    for (x, y) in ((4, 5), (11, 10), (7, 12)):
        t.set(x, y, "grey2"); t.set(x + 1, y, "grey3"); t.set(x, y - 1, "grey")
    tiles.append(t)
    t = autumn_base(33)                                                        # сухой куст
    blades(t, 34, 10, ["earth", "wood2"], tall=5)
    tiles.append(t)
    t = autumn_base(35)                                                        # ковыль
    blades(t, 36, 6, ["sand", "ochre"], tall=4)
    tiles.append(t)
    return sheet(tiles)


def snow_tile(seed, density):
    """Пасмурный снег: основа светло-серо-голубая, белые блики редкие, дизеринг."""
    r = random.Random(seed)
    t = Canvas(16, 16, rgb("snow2"))
    for y in range(16):
        for x in range(16):
            if (x + y) % 2 == 0 and r.random() < density:  # дизеринг только у снега
                t.set(x, y, "snow")
            elif r.random() < 0.05:
                t.set(x, y, "ice")
    for _ in range(2):
        x, y = r.randint(1, 14), r.randint(1, 14)
        t.set(x, y, "ice2")
    return t


def steppe_snow():
    tiles = [snow_tile(40 + i, 0.24) for i in range(3)]                     # снег x3 (один тон)
    t = snow_tile(43, 0.24)                                                  # снег на траве
    blades(t, 44, 6, ["green", "green2"], tall=3)
    tiles.append(t)
    t = snow_tile(45, 0.24)                                                  # сугроб-вал
    for y in range(16):                       # край волнистый, период 16 — тайлы встают друг на друга без шва
        left = 1 + round(1.2 + 1.2 * math.sin(y * math.pi / 8))
        right = 14 - round(1.2 + 1.2 * math.cos(y * math.pi / 8))
        for x in range(left, right + 1):
            t.set(x, y, "snow" if x < right - 2 else "snow2")
        t.set(right + 1, y, "ice")            # тень справа: свет сверху-слева
    tiles.append(t)
    t = Canvas(16, 16, rgb("snow"))                                          # край оврага (сверху снег)
    r = random.Random(46)
    for x in range(16):
        edge = 7 + (1 if r.random() < 0.4 else 0)
        for y in range(edge, 16):
            t.set(x, y, "ice2" if y < edge + 3 else "night")
        t.set(x, edge - 1, "ice")
    tiles.append(t)
    t = Canvas(16, 16, rgb("night"))                                         # дно оврага
    for y in range(16):
        for x in range(16):
            if (x + y) % 2 == 0 and r.random() < 0.25:
                t.set(x, y, "night2")
    tiles.append(t)
    t = snow_tile(47, 0.24)                                                  # следы
    for k in range(4):
        t.set(4 + k * 3, 4 + k * 2, "ice"); t.set(5 + k * 3, 5 + k * 2, "snow2")
    tiles.append(t)
    for i, amount in enumerate((0.3, 0.6)):                                  # переход: иней на траве
        r = random.Random(48 + i)
        t = noise_tile(49 + i, "grass", ["ochre", "earth"], 0.10)
        for y in range(16):
            for x in range(16):
                if (x + y) % 2 == 0 and r.random() < amount * 1.6:
                    t.set(x, y, "snow" if r.random() < 0.7 else "snow2")
        tiles.append(t)
    tiles.append(snow_tile(52, 0.75))                                        # глубокий снег (холм волчицы)
    return sheet(tiles)


def steppe_thaw():
    """Переход осень → снег: 6 тайлов-полос × 2 варианта. Доля снега растёт
    по пикселям слева направо (не по клеткам), поэтому ряд тайлов 0..5 — плавный
    градиент без ступенек. Комки снега — шум 2x2, края тайлов совпадают."""
    tiles = []
    for variant in range(2):
        for k in range(6):
            grass = autumn_base(70 + variant * 6 + k)
            snow = snow_tile(80 + variant * 6 + k, 0.24)
            r = random.Random(90 + variant * 6 + k)
            blocks = [[r.random() for _ in range(8)] for _ in range(8)]
            t = Canvas(16, 16)
            for y in range(16):
                for x in range(16):
                    level = (k * 16 + x + 0.5) / 96.0             # 0 слева … 1 справа
                    value = 0.55 * r.random() + 0.45 * blocks[y // 2][x // 2]
                    t.px[y][x] = snow.px[y][x] if value < level else grass.px[y][x]
            tiles.append(t)
    return sheet(tiles)


# ---------- TS_Aul ----------
def aul():
    tiles = []
    tiles.append(noise_tile(50, "clay", ["clay2", "sand"], 0.14))           # земля двора
    t = Canvas(16, 16, rgb("clay"))                                          # глиняная стена
    for y in range(16):
        for x in range(16):
            if y % 4 == 3 or (x + (y // 4) * 4) % 8 == 7:
                t.set(x, y, "clay2")
            elif y % 4 == 0:
                t.set(x, y, "sand")
    tiles.append(t)
    t = Canvas(16, 16)                                                       # деревянный забор
    for x in (1, 14):
        t.rect(x, 2, x + 1, 15, "wood2")
    for y0 in (5, 10):
        t.rect(0, y0, 15, y0 + 2, "wood")
        t.rect(0, y0, 15, y0, "clay")
    tiles.append(t)
    t = Canvas(16, 16, rgb("wood"))                                          # ворота (доски)
    for x in range(0, 16, 4):
        t.rect(x, 0, x, 15, "wood2")
    t.rect(0, 3, 15, 3, "wood2"); t.rect(0, 12, 15, 12, "wood2")
    t.set(12, 8, "grey")
    tiles.append(t)
    t = Canvas(16, 16, rgb("wood2"))                                         # крыша
    for y in range(0, 16, 3):
        t.rect(0, y, 15, y, "wood")
    tiles.append(t)
    t = noise_tile(51, "clay2", ["clay", "earth"], 0.2)                      # утоптанная земля
    tiles.append(t)
    return sheet(tiles)


# ---------- TS_Mazar ----------
def mazar():
    tiles = []
    t = Canvas(16, 16, rgb("sand"))                                          # саманный кирпич
    for y in range(16):
        for x in range(16):
            if y % 4 == 3 or (x + (4 if (y // 4) % 2 else 0)) % 8 == 7:
                t.set(x, y, "clay")
    tiles.append(t)
    t = Canvas(16, 16, rgb("sand"))                                          # пол внутри
    for y in range(16):
        for x in range(16):
            if x % 8 == 0 or y % 8 == 0:
                t.set(x, y, "clay")
    t.set(3, 3, "ochre"); t.set(11, 12, "ochre")
    tiles.append(t)
    t = Canvas(16, 16, rgb("clay"))                                          # купол (сверху)
    for y in range(16):
        for x in range(16):
            if (x - 7.5) ** 2 + (y - 7.5) ** 2 < 30:
                t.set(x, y, "sand" if x + y < 14 else "clay2")
    tiles.append(t)
    t = Canvas(16, 16, rgb("sand"))                                          # дверной проём
    t.ellipse(8, 6, 4, 4, "outline"); t.rect(4, 6, 11, 15, "outline")
    tiles.append(t)
    return sheet(tiles)


# ---------- объекты (B4) ----------
def prop_stone():
    c = Canvas(32, 26)
    c.ellipse(16, 15, 14, 10, "grey2"); c.ellipse(13, 10, 9, 6, "grey2")
    c.shade("grey2", "grey", "grey3")
    for (x, y) in ((10, 12), (18, 17), (22, 11)):
        c.set(x, y, "grey3")
    c.outline()
    return c


def prop_tombstone():
    c = Canvas(14, 20)
    c.rect(2, 5, 11, 18, "grey2"); c.ellipse(7, 5, 5, 4, "grey2")
    c.shade("grey2", "grey", "grey3")
    c.set(7, 7, "grey3"); c.set(6, 8, "grey3"); c.set(8, 8, "grey3"); c.set(7, 9, "grey3")  # знак
    c.rect(4, 12, 9, 12, "grey3"); c.rect(4, 14, 9, 14, "grey3")
    c.outline()
    return c


def prop_tree():
    """Голое зимнее дерево: ствол и ветки линиями, снег на ветках."""
    c = Canvas(40, 52)

    def line(x0, y0, x1, y1, thick):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(n + 1):
            x = round(x0 + (x1 - x0) * i / n)
            y = round(y0 + (y1 - y0) * i / n)
            c.rect(x, y, x + thick - 1, y, "wood2")

    line(19, 50, 19, 20, 3)                                   # ствол
    c.rect(17, 47, 23, 50, "wood2")                           # корни
    for (x0, y0, x1, y1, t) in ((19, 34, 8, 22, 2), (21, 30, 32, 18, 2), (20, 24, 12, 10, 2),
                                (20, 22, 27, 6, 2), (20, 20, 20, 4, 2), (10, 24, 4, 18, 1),
                                (30, 20, 36, 14, 1), (13, 12, 9, 6, 1), (25, 10, 30, 4, 1),
                                (15, 28, 10, 30, 1), (26, 26, 33, 28, 1)):
        line(x0, y0, x1, y1, t)
    c.shade("wood2", "wood", "shadow")
    c.outline()
    for (x, y) in ((8, 21), (31, 17), (12, 9), (26, 5), (20, 3), (4, 17), (35, 13)):
        c.set(x, y, "snow"); c.set(x + 1, y, "snow2")
    return c


def prop_bush():
    """Сухой степной куст (караган): голые прутья веером из одной точки."""
    c = Canvas(18, 14)
    for (x1, y1) in ((2, 5), (4, 2), (7, 1), (9, 0), (11, 1), (14, 2), (16, 5), (6, 4), (12, 4)):
        n = max(abs(x1 - 9), abs(y1 - 13), 1)
        for i in range(n + 1):
            c.set(round(9 + (x1 - 9) * i / n), round(13 + (y1 - 13) * i / n), "wood2")
    for (x, y) in ((4, 2), (9, 0), (14, 2), (7, 1)):
        c.set(x, y, "snow")                   # снег на кончиках
    for (x, y) in ((5, 5), (13, 6), (10, 3)):
        c.set(x, y, "ochre")                  # сухие листья
    c.rect(7, 12, 11, 13, "wood2")
    c.outline()
    return c


def prop_firepit():
    c = Canvas(18, 12)
    c.ellipse(9, 6, 7, 4, "shadow")
    for (x, y) in ((2, 6), (5, 3), (9, 2), (13, 3), (16, 6), (13, 9), (9, 10), (5, 9)):
        c.rect(x - 1, y - 1, x, y, "grey2"); c.set(x - 1, y - 1, "grey")
    c.set(8, 6, "earth"); c.set(10, 5, "wood2"); c.set(7, 5, "wood2")
    c.outline()
    return c


def prop_barn():
    c = Canvas(64, 52)
    c.rect(2, 22, 61, 50, "wood")                          # стены
    for x in range(2, 62, 5):
        c.rect(x, 22, x, 50, "wood2")
    c.rect(2, 4, 61, 21, "wood2")                          # крыша
    for y in range(6, 21, 3):
        c.rect(2, y, 61, y, "shadow")
    c.rect(24, 32, 39, 50, "outline")                      # двери
    c.rect(25, 33, 31, 50, "wood2"); c.rect(32, 33, 38, 50, "wood2")
    c.set(30, 41, "grey"); c.set(33, 41, "grey")
    c.shade("wood", "clay", "wood2")
    c.outline()
    return c


def prop_house():
    c = Canvas(48, 42)
    c.rect(2, 14, 45, 40, "clay")                          # глиняные стены
    for y in range(18, 40, 5):
        c.rect(2, y, 45, y, "clay2")
    c.rect(1, 6, 46, 13, "wood2")                          # плоская крыша
    c.rect(1, 6, 46, 7, "wood")
    c.rect(8, 20, 15, 27, "outline"); c.rect(9, 21, 14, 26, "ice2")  # окно
    c.set(9, 21, "snow2"); c.rect(11, 21, 11, 26, "wood2")
    c.rect(28, 24, 37, 40, "outline"); c.rect(29, 25, 36, 40, "wood")  # дверь
    c.shade("clay", "sand", "clay2")
    c.outline()
    return c


def prop_mazar():
    c = Canvas(80, 84)
    c.rect(6, 36, 73, 82, "sand")                          # стены
    for y in range(36, 82):
        for x in range(6, 74):
            if y % 4 == 3 or (x + (4 if (y // 4) % 2 else 0)) % 8 == 7:
                c.set(x, y, "clay")
    c.ellipse(40, 32, 22, 22, "sand")                       # купол
    c.rect(18, 32, 61, 37, "sand")
    c.ellipse(40, 4, 2, 3, "ochre")                         # навершие
    c.rect(39, 6, 40, 11, "clay2")
    c.rect(32, 58, 47, 82, "outline"); c.ellipse(40, 58, 8, 8, "outline")  # арка входа
    for x in (6, 70):                                       # угловые башенки
        c.rect(x, 28, x + 3, 82, "clay")
        c.ellipse(x + 2, 27, 3, 3, "ochre")
    c.shade("sand", "ochre", "clay")
    c.outline()
    return c


def prop_gate():
    c = Canvas(10, 48)
    c.rect(1, 1, 8, 46, "wood")
    for y in range(4, 46, 6):
        c.rect(1, y, 8, y, "wood2")
    c.set(6, 24, "grey"); c.set(6, 25, "grey3")
    c.shade("wood", "clay", "wood2")
    c.outline()
    return c


def snowflake():
    """Снежинка 3x3: белая, с тенью снизу-справа, чтобы была видна и на снегу."""
    c = Canvas(3, 3)
    c.set(0, 0, "snow"); c.set(1, 0, "snow"); c.set(0, 1, "snow"); c.set(1, 1, "snow2")
    c.set(2, 1, "ice"); c.set(1, 2, "ice"); c.set(2, 2, "ice2")
    return c


def shadow(w, h):
    """Тень под объектом: белый овал, цвет задаёт SpriteRenderer.color (цвет из палитры)."""
    c = Canvas(w, h)
    c.ellipse(w / 2, h / 2, w / 2, h / 2, "snow")
    return c


def an_sheep(lame=False):
    """Овца 16x12 (GDD): шерсть грязно-белая, морда и ноги тёмные. Смотрит вправо."""
    c = Canvas(16, 12)
    for x in (4, 6, 10, 12):                                 # ноги
        c.rect(x, 8, x, 11, "shadow")
    c.ellipse(7.5, 6, 6.5, 4.5, "snow2")                      # туловище
    for (x, y) in ((3, 4), (6, 3), (9, 3), (5, 7), (10, 6), (8, 8)):  # кудри
        c.set(x, y, "ice")
    c.shade("snow2", "snow", "ice")
    c.ellipse(13.5, 5, 2.5, 2.5, "shadow")                    # голова
    c.set(14, 4, "outline"); c.set(12, 3, "grey3")            # глаз и ухо
    if lame:
        c.rect(10, 9, 10, 10, "red")                          # повязка на ноге
        c.rect(12, 8, 12, 11, CLEAR)                          # поджатая нога
        c.rect(12, 8, 12, 9, "shadow")
    c.outline()
    return c


def an_wolf():
    """Волк 20x12 (GDD): серый, светлое брюхо, хвост поленом. Смотрит вправо."""
    c = Canvas(20, 12)
    for x in (5, 7, 13, 15):
        c.rect(x, 7, x, 11, "grey3")
    c.ellipse(10, 6, 7, 3.5, "grey2")                         # туловище
    c.rect(1, 4, 4, 5, "grey2"); c.rect(0, 5, 2, 6, "grey2")  # хвост
    c.ellipse(16.5, 4, 2.5, 2.5, "grey2")                     # голова
    c.rect(18, 4, 19, 5, "grey2")                             # морда
    c.set(15, 1, "grey2"); c.set(17, 1, "grey2")              # уши
    c.shade("grey2", "grey", "grey3")
    c.rect(8, 8, 13, 8, "grey")                               # светлое брюхо
    c.set(17, 3, "red")                                       # глаз
    c.outline()
    return c


def an_horse():
    """Конь Орлик 24x20: гнедой, тёмная грива, привязан (смотрит влево)."""
    c = Canvas(24, 20)
    for x in (6, 8, 15, 17):
        c.rect(x, 12, x, 19, "wood2")
        c.set(x, 19, "outline")
    c.ellipse(12, 10, 8, 4, "wood")                           # туловище
    c.rect(3, 3, 6, 10, "wood")                               # шея
    c.ellipse(3, 4, 3, 2, "wood")                             # голова
    c.rect(0, 4, 2, 6, "wood")
    c.shade("wood", "clay", "wood2")
    c.rect(5, 2, 7, 8, "shadow")                              # грива
    c.rect(20, 8, 22, 14, "shadow")                           # хвост
    c.set(2, 3, "outline")                                    # глаз
    c.outline()
    return c


def flame(frame):
    """Пламя костра 14x18, 2 кадра (языки качаются влево-вправо)."""
    c = Canvas(14, 18)
    sway = -1 if frame == 0 else 1
    c.ellipse(7, 12, 6, 5, "fire3")
    c.ellipse(7 + sway * 0.5, 10, 4.5, 6, "fire2")
    c.ellipse(7 + sway, 9, 2.5, 4.5, "fire")
    c.set(7 + sway * 2, 2, "fire2"); c.set(7 + sway * 2, 3, "fire2"); c.set(4 - sway, 5, "fire3")
    for x in (2, 5, 8, 11):                                   # поленья
        c.rect(x, 16, x + 1, 17, "wood2")
    return c


if __name__ == "__main__":
    steppe_autumn().save(os.path.join(ROOT, "TS_Steppe_Autumn.png"))
    steppe_snow().save(os.path.join(ROOT, "TS_Steppe_Snow.png"))
    steppe_thaw().save(os.path.join(ROOT, "TS_Steppe_Thaw.png"))
    aul().save(os.path.join(ROOT, "TS_Aul.png"))
    mazar().save(os.path.join(ROOT, "TS_Mazar.png"))
    snowflake().save(os.path.join(ROOT, "SPR_Snowflake.png"))
    props = {
        "PROP_Stone": prop_stone, "PROP_Tombstone": prop_tombstone, "PROP_Tree": prop_tree,
        "PROP_Bush": prop_bush, "PROP_FirePit": prop_firepit, "PROP_Barn": prop_barn,
        "PROP_House": prop_house, "PROP_Mazar": prop_mazar, "PROP_Gate": prop_gate,
    }
    for name, fn in props.items():
        fn().save(os.path.join(ITEMS, name + ".png"))
    ANIMALS = os.path.join(os.path.dirname(ROOT), "Animals")
    an_sheep().save(os.path.join(ANIMALS, "AN_Sheep.png"))
    an_sheep(lame=True).save(os.path.join(ANIMALS, "AN_Sheep_Lame.png"))
    an_wolf().save(os.path.join(ANIMALS, "AN_Wolf.png"))
    an_horse().save(os.path.join(ANIMALS, "AN_Horse_Orlik.png"))
    flame(0).save(os.path.join(ITEMS, "PROP_Flame_0.png"))
    flame(1).save(os.path.join(ITEMS, "PROP_Flame_1.png"))
    for name, (w, h) in {"S": (14, 4), "M": (26, 6), "L": (58, 10)}.items():
        shadow(w, h).save(os.path.join(ROOT, "SPR_Shadow_" + name + ".png"))
