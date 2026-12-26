"""44 more emblems, one for every new genre: cells 92-135. They are shown small, so they are simple. Original artwork, no fonts."""
from draw import *


def grid(x, y, n, m, s, col):
    return "".join(flat(f"M{x+i*s} {y+k*s}h{s}v{s}h{-s}Z", col) for i in range(n) for k in range(m) if (i + k) % 2)


def builder():
    return turn(-40, r(54, 40, 20, 86, 8, "#B5703C", 5) + p("M22 12H92C106 14 112 26 112 40H84V46H22Z", STEEL, 7))


def racing():
    b = "M28 12H118V76H28Z"
    return tube("M22 8V122", STEEL, 7) + p(b, WHITE, 0) + clip(b, grid(28, 12, 4, 3, 22.5, INK)) + line(b)


def puzzle():
    return p("M14 40H46C36 18 76 18 66 40H96V68C118 58 118 100 96 90V120H68C76 100 38 100 46 120H14V90C34 98 34 60 14 68Z", GREEN, 8)


def detective():
    return tube("M80 80L114 114", "#B5703C", 16) + c(52, 52, 42, PURPLE, 5) + c(52, 52, 29, "#CDEBFF", 5) + shine("M36 50C37 42 43 37 50 36", 7)


def golf():
    return e(64, 108, 54, 14, GREEN, 4) + tube("M58 104V10", STEEL, 6) + p("M60 8L112 30L60 54Z", RED, 6) + c(92, 96, 14, WHITE, 4)


def chess():
    return p("M44 58H84L92 98H36Z", "#EDE6FF", 7) + r(34, 50, 60, 14, 6, "#EDE6FF", 4) + c(64, 30, 25, "#EDE6FF", 7) + r(22, 96, 84, 24, 7, "#EDE6FF", 6)


def poker():
    return p("M64 78L78 120H50Z", "#454B78", 4) + p("M64 4C76 28 118 44 118 74C118 102 80 104 64 82C48 104 10 102 10 74C10 44 52 28 64 4Z", "#454B78", 9)


def karaoke():
    return turn(40, p("M50 58H78L72 126H56Z", "#454B78", 5) + c(64, 32, 30, STEEL, 7) + r(36, 50, 56, 15, 6, YELLOW, 4) + line("M48 22L78 44M50 42L76 18", "#7F8FB8", 5))


def disco():
    b = "M112 70A48 48 0 1 1 16 70A48 48 0 1 1 112 70Z"
    return tube("M64 20V0", STEEL, 5) + p(b, PINK, 9) + clip(b, line("M10 54H118M10 86H118M64 20V120M42 20C26 50 26 90 42 120M86 20C102 50 102 90 86 120", "#FFFFFF", 4)) + line(b)


def kitchen():
    return (tube("M88 88L120 120", RED, 15) + c(54, 54, 50, "#59618A", 6)
            + p("M30 44C32 24 54 30 62 26C80 20 92 38 82 52C80 60 88 72 74 80C62 88 56 76 46 80C30 84 18 66 30 44Z", WHITE, 0, o=False) + dot(56, 54, 14, YELLOW) + dot(51, 49, 4, WHITE))


def fishing():
    return tube("M74 24V84C74 120 24 120 24 82", STEEL, 11) + p("M10 88L24 58L42 84Z", STEEL, 4) + c(74, 18, 13, RED, 3)


def mining():
    return turn(45, r(55, 20, 18, 106, 7, "#B5703C", 5) + p("M2 50C20 4 108 4 126 50C100 32 28 32 2 50Z", STEEL, 6))


def heist():
    return (p("M46 34C10 58 4 118 34 120H94C124 118 118 58 82 34Z", "#5FBF6A", 9) + p("M42 8L54 16L64 8L74 16L86 8L80 34H48Z", "#5FBF6A", 4) + r(40, 30, 48, 12, 6, YELLOW, 3)
            + line("M64 56V108", INK, 6) + line("M78 68C74 60 50 60 50 72C50 84 78 78 78 92C78 104 52 104 49 95", INK, 7))


def hacker():
    return r(6, 16, 116, 96, 12, "#2B2F4E", 0) + p("M6 38V28C6 20 12 16 18 16H110C116 16 122 20 122 28V38Z", STEEL, 0) + dot(22, 27, 4.5, RED) + dot(37, 27, 4.5, YELLOW) + line("M26 58L46 74L26 90", "#5CFF8A", 9) + line("M60 92H92", "#5CFF8A", 9)


def escape():
    return tube("M64 62V116M64 92H88M64 112H94", YELLOW, 12) + c(64, 36, 31, YELLOW, 7) + c(64, 36, 12, WHITE, 0)


def pharmacy():
    return turn(45, r(36, 0, 56, 128, 28, WHITE, 7) + p("M36 64V28C36 -10 92 -10 92 28V64Z", RED, 7) + shine("M50 26V46", 7))


def rescue():
    ring = "M64 8A56 56 0 1 0 64.1 8ZM64 42A22 22 0 1 1 63.9 42Z"
    wedge = "".join(turn(a, flat("M50 0H78L72 50H56Z", RED)) for a in (45, 135, 225, 315))
    return c(64, 64, 56, WHITE, 8) + clip("M8 64A56 56 0 1 1 120 64A56 56 0 1 1 8 64Z", wedge) + c(64, 64, 22, BLUE, 0) + f'<circle cx="64" cy="64" r="56" fill="none" stroke="{INK}" stroke-width="@S@"/>'


def delivery():
    return p("M10 36L64 60V122L10 96Z", "#D99A5B", 0) + p("M118 36L64 60V122L118 96Z", "#B5703C", 0) + p("M64 8L118 36L64 60L10 36Z", "#F2BE82", 0) + p("M84 18L98 25L44 51V70L30 63V45Z", RED, 0)


def rush():
    return (p("M10 34C24 44 38 42 44 28L62 40C70 62 90 66 108 70C120 74 122 84 120 94H10Z", ORANGE, 7) + r(6, 90, 116, 18, 8, WHITE, 4)
            + line("M58 52L70 44M68 62L80 54", WHITE, 6) + p("M16 72C34 78 46 70 54 84H16Z", YELLOW, 0))


def boxing():
    return r(34, 92, 58, 28, 6, WHITE, 5) + p("M30 92C14 72 14 10 58 8C100 6 116 26 112 54C110 76 98 82 96 94Z", RED, 9) + p("M30 62C12 58 6 40 18 32C32 26 40 42 54 44C66 48 64 64 52 66Z", RED, 5) + shine("M54 22C64 18 76 18 84 22", 6)


def bowling():
    return p("M64 4C82 4 84 22 78 38C74 52 92 64 92 90C92 110 84 122 64 122C44 122 36 110 36 90C36 64 54 52 50 38C44 22 46 4 64 4Z", WHITE, 8) + p("M50 36H78L76 50H52Z", RED, 0)


def archery():
    return c(60, 68, 52, WHITE, 6) + c(60, 68, 37, RED, 0) + c(60, 68, 22, WHITE, 0) + dot(60, 68, 10, RED) + tube("M60 68L104 24", YELLOW, 6) + p("M98 30L100 10L116 2L118 14L128 18L118 32Z", BLUE, 3)


def airlines():
    return turn(45, p("M64 0C76 8 76 26 76 44L122 76V92L76 78V104L92 116V124L64 118L36 124V116L52 104V78L6 92V76L52 44C52 26 52 8 64 0Z", "#CFE3FF", 7))


def harbour():
    return tube("M64 34V112M38 48H90", BLUE, 11) + tube("M14 72C16 104 44 114 64 114C84 114 112 104 114 72", BLUE, 11) + p("M2 82L14 58L28 80ZM126 82L114 58L100 80Z", BLUE, 3) + c(64, 20, 15, BLUE, 4) + c(64, 20, 5, WHITE, 0)


def nights():
    return p("M78 6C40 16 34 74 74 90C90 96 104 92 116 84C104 114 74 126 46 116C8 102 -2 58 20 28C34 10 56 2 78 6Z", YELLOW, 9) + poly(star(98, 38, 22, 9), WHITE, 0)


def magic():
    return tube("M14 116L78 52", "#454B78", 12) + line("M14 116L24 106", WHITE, 12) + poly(star(84, 42, 40, 17), YELLOW, 6)


def alchemy():
    return (p("M50 14H78V48L110 100C116 114 108 122 96 122H32C20 122 12 114 18 100L50 48Z", "#DDF3FF", 5) + p("M38 72H90L108 102C112 112 106 117 96 117H32C22 117 16 112 20 102Z", PURPLE, 6)
            + r(42, 4, 44, 14, 5, "#B5703C", 3) + dot(54, 94, 7, "#D7BCFF") + dot(76, 86, 5, "#D7BCFF") + dot(80, 104, 6, "#D7BCFF"))


def loot():
    return p("M10 60V44C10 18 26 14 40 14H88C102 14 118 18 118 44V60Z", "#B5703C", 6) + r(10, 56, 108, 58, 5, "#B5703C", 7) + p("M26 14H40V114H26ZM88 14H102V114H88Z", YELLOW, 0) + line("M10 58H118") + r(50, 46, 28, 32, 5, YELLOW, 4) + line("M64 58V66", INK, 7)


def therapy():
    return r(22, 104, 12, 16, 3, "#B5703C", 0) + r(94, 104, 12, 16, 3, "#B5703C", 0) + r(20, 22, 88, 64, 18, TEAL, 7) + line("M64 26V70") + r(18, 68, 92, 36, 8, TEAL, 5) + r(4, 48, 26, 60, 12, TEAL, 5) + r(98, 48, 26, 60, 12, TEAL, 5)


def wedding():
    return c(64, 82, 40, YELLOW, 7) + c(64, 82, 24, WHITE, 0) + p("M42 4H86L102 22L64 58L26 22Z", "#8BE3FF", 6) + line("M26 22H102M50 22L64 54L78 22", INK, 4)


def birthday():
    return tube("M64 46V26", BLUE, 8) + p("M64 0C76 12 72 24 64 24C56 24 52 12 64 0Z", ORANGE, 2) + r(12, 46, 104, 70, 12, PINK, 7) + p("M12 58C12 50 18 46 24 46H104C110 46 116 50 116 58V68C106 84 98 66 90 72C80 90 72 68 62 72C52 90 44 68 36 72C26 84 18 72 12 72Z", WHITE, 0) + line("M20 100H108", YELLOW, 6)


def christmas():
    return r(52, 98, 24, 24, 3, "#B5703C", 4) + p("M64 34L116 102H12Z", GREEN, 7) + p("M64 8L104 64H24Z", GREEN, 7) + poly(star(64, 10, 17, 7), YELLOW, 0) + dot(54, 50, 6, RED) + dot(78, 56, 6, YELLOW) + dot(40, 88, 7, YELLOW) + dot(66, 84, 7, PINK) + dot(90, 90, 7, RED)


def halloween():
    return tube("M64 30C62 16 70 12 78 8", GREEN, 9) + e(34, 74, 30, 42, ORANGE, 5) + e(94, 74, 30, 42, ORANGE, 5) + e(64, 74, 34, 46, ORANGE, 7) + p("M34 60L56 66L36 76ZM94 60L72 66L92 76Z", INK, 0) + p("M30 88L44 94L54 88L64 96L74 88L84 94L98 88C90 110 38 110 30 88Z", INK, 0)


def demolition():
    return tube("M82 34C88 14 104 22 110 12", "#D9B27C", 6) + poly(star(112, 14, 16, 7, 6), YELLOW, 0) + turn(35, r(52, 8, 26, 22, 4, "#59618A", 0)) + c(56, 76, 46, "#59618A", 9) + shine("M28 70C30 58 38 50 48 48", 8)


def invasion():
    return p("M44 78H84L104 124H24Z", "#FFF3A0", 0, o=False) + p("M34 52C34 4 94 4 94 52Z", "#A8F0FF", 6) + e(64, 62, 60, 22, PURPLE, 6) + dot(28, 62, 6, YELLOW) + dot(52, 70, 6, YELLOW) + dot(76, 70, 6, YELLOW) + dot(100, 62, 6, YELLOW)


def painter():
    return p("M62 10C100 6 124 30 120 58C116 82 92 66 82 78C72 92 90 104 74 114C40 122 6 100 6 64C6 34 30 12 62 10Z", "#E2B07A", 7) + dot(36, 48, 10, RED) + dot(62, 32, 10, YELLOW) + dot(92, 42, 10, BLUE) + dot(34, 78, 10, GREEN) + c(58, 94, 8, WHITE, 0)


def paparazzi():
    return p("M40 30L48 14H80L88 30Z", "#59618A", 3) + r(6, 28, 116, 82, 12, "#59618A", 8) + r(12, 38, 22, 12, 3, YELLOW, 0) + c(66, 70, 31, STEEL, 5) + c(66, 70, 19, BLUE, 5) + dot(59, 63, 6, WHITE) + dot(107, 44, 5, RED)


def radio():
    return tube("M34 40L92 6", STEEL, 5) + r(6, 38, 116, 76, 12, ORANGE, 8) + c(42, 78, 25, "#3B4168", 0) + c(42, 78, 11, STEEL, 0) + r(78, 52, 34, 16, 3, "#FFF3A0", 0) + c(86, 92, 8, WHITE, 0) + c(106, 92, 8, WHITE, 0)


def academy():
    return p("M28 60H100V94C84 110 44 110 28 94Z", "#454B78", 5) + p("M64 16L126 50L64 82L2 50Z", "#59618A", 7) + tube("M64 50L108 60V96", YELLOW, 5) + p("M100 92H116L120 116H96Z", YELLOW, 3)


def casino():
    return tube("M36 82C38 50 60 28 88 14M92 86C94 56 92 34 88 14", GREEN, 6) + p("M88 14C100 -2 118 4 124 14C112 28 98 26 88 14Z", GREEN, 3) + c(34, 90, 29, RED, 7) + c(94, 92, 29, RED, 7) + shine("M20 84C22 78 26 75 30 74", 6) + shine("M80 86C82 80 86 77 90 76", 6)


def orchestra():
    return p("M44 16L112 4V28L44 40Z", PURPLE, 3) + tube("M46 98V30M108 86V20", PURPLE, 7) + e(32, 100, 23, 17, PURPLE, 5, (-18, 32, 100)) + e(94, 88, 23, 17, PURPLE, 5, (-18, 94, 88))


def magnet():
    return turn(20, p("M12 14H46V66C46 90 82 90 82 66V14H116V66C116 136 12 136 12 66Z", RED, 8) + p("M12 14H46V40H12ZM82 14H116V40H82Z", WHITE, 4))


def weather():
    return tube("M64 56V106C64 124 40 122 42 106", "#B5703C", 7) + p("M4 66C6 28 32 12 64 12C96 12 122 28 124 66C112 54 96 54 86 66C78 54 50 54 42 66C32 54 16 54 4 66Z", BLUE, 7) + p("M42 66C44 40 52 22 64 12C76 22 84 40 86 66C78 54 50 54 42 66Z", YELLOW, 4) + tube("M64 12V4", INK, 1)


def rewards():
    return p("M64 34C40 34 24 22 32 10C44 -2 62 16 64 34C66 16 84 -2 96 10C104 22 88 34 64 34Z", YELLOW, 4) + r(14, 52, 100, 66, 6, PURPLE, 7) + r(6, 32, 116, 26, 6, PURPLE, 5) + p("M52 32H76V118H52Z", YELLOW, 0)


GENRES2 = [
    builder, racing, puzzle, detective, golf, chess, poker, karaoke, disco, kitchen, fishing,
    mining, heist, hacker, escape, pharmacy, rescue, delivery, rush, boxing, bowling, archery,
    airlines, harbour, nights, magic, alchemy, loot, therapy, wedding, birthday, christmas,
    halloween, demolition, invasion, painter, paparazzi, radio, academy, casino, orchestra,
    magnet, weather, rewards,
]
