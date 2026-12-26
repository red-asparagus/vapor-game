"""The drawings, in sheet order; the first 48 are here. Original artwork, no fonts."""
import math

from draw import *
from genres2 import GENRES2
from nouns2 import NOUNS2



# ---------------------------------------------------------------- nouns 0-19
def tax():
    return (p("M20 12H88V112L77 103L65 112L54 103L43 112L31 103L20 112Z", WHITE)
            + r(20, 12, 68, 20, 2, TEAL, 0)
            + line("M34 46H72M34 60H60M34 74H50", "#8FA0CC", 7)
            + c(86, 84, 29, YELLOW)
            + line("M86 66V102", INK, 6) + line("M97 76C94 69 76 69 76 77C76 86 97 82 97 91C97 99 78 99 75 92", INK, 7))


def goose():   # sunglasses: far too confident
    body = ("M44 14C58 14 64 24 62 38C60 52 60 58 68 60C84 60 100 62 118 48"
            "C122 76 106 102 74 102C46 102 34 86 38 64C41 48 40 44 36 40C24 36 28 14 44 14Z")
    return (tube("M66 100V116H54M84 100V116H72", ORANGE, 6)
            + p("M34 26L6 36C10 45 24 44 36 40Z", ORANGE, 4)
            + p(body, WHITE, 7)
            + p("M66 74C80 68 96 72 106 66C104 84 88 92 74 88C66 86 62 79 66 74Z", "#CFE0FF", 5)
            + p("M39 53L62 51L62 62L38 65Z", RED, 3)
            + flat("M22 18H66V26H60C60 44 32 44 29 26H22Z", INK)
            + line("M39 26L45 33", "#7FD8FF", 5))


def lawn():
    grass = "M4 114V92L12 100L18 84L28 98L36 82L46 98L56 84L66 98L76 82L86 98L96 84L104 98L112 84L118 98L124 92V114Z"
    return (tube("M84 66L114 16H100", STEEL, 6)
            + p("M16 88V66C16 56 22 52 32 52H84C94 52 98 60 98 70V88Z", RED)
            + r(34, 34, 34, 20, 5, YELLOW, 5)
            + c(32, 86, 16, STEEL, 5) + dot(32, 86, 5)
            + c(84, 86, 16, STEEL, 5) + dot(84, 86, 5)
            + p(grass, GREEN, 5))


def dungeon():
    return (p("M12 116V58C12 28 34 10 64 10C94 10 116 28 116 58V116Z", "#8E83C9", 7)
            + line("M64 10V30M27 26L41 42M101 26L87 42M12 62H32M96 62H116M12 90H32M96 90H116")
            + p("M32 116V62C32 44 46 32 64 32C82 32 96 44 96 62V116Z", ORANGE, 0)
            + flat("M46 116V80C46 66 82 66 82 80V116Z", YELLOW)
            + line("M48 40V116M64 32V116M80 40V116M32 66H96M32 92H96", INK, 7)
            + line("M32 116V62C32 44 46 32 64 32C82 32 96 44 96 62V116Z"))


def elevator():
    return (r(12, 10, 104, 108, 8, STEEL)
            + r(24, 40, 40, 78, 1, TEAL, 5) + r(64, 40, 40, 78, 1, TEAL, 5)
            + p("M44 62L57 84H31Z", YELLOW, 0) + p("M84 90L97 68H71Z", RED, 0)
            + r(38, 18, 52, 14, 5, INK, 0, o=False)
            + dot(50, 25, 4, RED) + dot(64, 25, 4, YELLOW) + dot(78, 25, 4, GREEN))


def potato():   # monocle and bow tie: takes itself seriously
    return (p("M34 24C50 8 86 8 100 30C114 52 112 88 90 104C68 118 34 112 22 90C10 68 18 40 34 24Z", "#D9954A", 9)
            + e(52, 26, 7, 4, "#A8662C", 0, None, False) + e(28, 78, 5, 4, "#A8662C", 0, None, False)
            + e(84, 28, 5, 3.5, "#A8662C", 0, None, False) + e(100, 80, 5, 4, "#A8662C", 0, None, False)
            + eye(44, 56, 7) + line("M32 42L52 46M72 42L94 36")
            + line("M97 62C104 76 102 86 98 96", YELLOW, 4)
            + c(82, 56, 15, "#D8F6FF", 0) + dot(82, 57, 7) + dot(79, 54, 2.5, WHITE)
            + line("M50 82H74")
            + p("M62 106L36 94V120Z", RED, 4) + p("M62 106L88 94V120Z", RED, 4) + c(62, 106, 8, RED, 0))


def wizard():
    return (p("M30 66C26 90 42 114 64 122C86 114 102 90 98 66Z", WHITE, 7)
            + p("M38 60H90V72C90 84 78 88 64 88C50 88 38 84 38 72Z", "#FFC59E", 0)
            + p("M64 80C54 76 44 82 40 92C52 96 60 94 64 88C68 94 76 96 88 92C84 82 74 76 64 80Z", WHITE, 3)
            + eye(52, 73, 5) + eye(76, 73, 5)
            + p("M30 58C40 40 46 18 78 4C74 14 82 18 90 22C84 24 82 28 84 34C88 44 92 50 98 58Z", PURPLE, 8)
            + e(64, 58, 54, 10, PURPLE, 5)
            + poly(star(62, 34, 12, 5.4), YELLOW, 0))


def parking():
    return (r(56, 78, 14, 42, 3, STEEL, 4)
            + r(20, 6, 86, 80, 14, BLUE)
            + line("M29 24V20C29 17 31 15 34 15H92", "#A9D6FF", 4)
            + '<path fill-rule="evenodd" fill="#FFFFFF" d="M46 20H68C82 20 90 28 90 40C90 52 82 60 68 60H61V72H46ZM61 33V47H67C72 47 75 45 75 40C75 35 72 33 67 33Z"/>'
            + p("M8 112V100C8 96 12 94 18 93L26 80H56L68 93C76 94 80 97 80 102V112Z", RED, 5)
            + p("M32 86H51L57 94H27Z", "#BDF3FF", 0)
            + c(26, 112, 8, STEEL, 0) + c(62, 112, 8, STEEL, 0))


def zombie():   # tired office worker: heavy lids, shirt and tie
    skin = "#7ED957"
    return (p("M14 122C14 104 34 98 64 98C94 98 114 104 114 122Z", WHITE, 5)
            + r(10, 48, 16, 24, 7, skin, 4) + r(102, 48, 16, 24, 7, skin, 4)
            + r(22, 18, 84, 84, 24, skin, 8)
            + p("M22 42C18 16 38 4 50 10C58 0 74 2 78 10C94 4 110 20 106 42L96 34L86 44L76 34L64 44L52 34L42 44L32 34Z", PURPLE, 5)
            + tired_eye(44, 60, 17, WHITE, "#5BB53C") + tired_eye(85, 60, 14, YELLOW, "#5BB53C")
            + line("M46 89H84") + p("M54 89H66V97H54Z", WHITE, 0)
            + p("M57 102H71L68 109L73 122H55L60 109Z", RED, 0))


def cube():
    return (p("M64 8L114 34L64 62L14 34Z", YELLOW, 0)
            + p("M14 34L64 62V120L14 92Z", PINK, 0)
            + p("M114 34L64 62V120L114 92Z", PURPLE, 0)
            + shine("M34 34L62 19", 6))


def office():   # one light still on
    w = ""
    for y in (30, 62):
        for x in (34, 68):
            w += r(x, y, 26, 21, 1, YELLOW if (x, y) == (68, 62) else "#1F4C9E", 0)
    return (r(48, 4, 30, 14, 3, RED, 4)
            + r(22, 16, 84, 102, 4, "#4FB0FF", 8) + w
            + r(50, 97, 27, 21, 2, ORANGE, 4)
            + p("M4 118C2 100 12 94 20 98C30 96 36 106 32 118Z", GREEN, 4)
            + p("M96 118C92 102 104 94 110 98C122 96 126 108 124 118Z", GREEN, 4))


def clicker():
    hand = ("M44 72V28C44 16 62 16 62 28V54C64 48 76 48 78 56C82 50 92 52 93 60"
            "C98 56 107 58 107 68V88C107 106 96 118 78 118H70C58 118 52 112 46 102L28 78"
            "C22 68 34 60 42 70Z")
    return (tube("M53 0V2M24 10L29 16M82 10L77 16M14 38H22M92 38H84", YELLOW, 7)
            + p(hand, SKIN, 7)
            + line("M62 54V70M78 57V71M93 62V73")
            + p("M46 104H104V124H46Z", RED, 4))


def farm():
    roof = "M8 60L24 30L54 10L84 30L100 60"
    return (r(88, 34, 26, 84, 10, STEEL, 6) + p("M86 46C86 24 116 24 116 46Z", TEAL, 4)
            + p("M14 118V58L26 30L54 12L82 30L94 58V118Z", RED, 6)
            + tube(roof, WHITE, 6)
            + r(43, 38, 22, 18, 2, YELLOW, 0)
            + r(30, 72, 48, 46, 1, "#C92B45", 0)
            + line("M34 76L74 114M74 76L34 114", WHITE, 7)
            + line("M30 72H78V118H30Z", INK, "@S+0.1@") + line("M30 72H78V118H30Z", WHITE, 4))


def queue():   # nobody at the front desk, nobody moving
    def man(x, y, col, skin):
        return (p(f"M{x-17} {y+70}V{y+34}C{x-17} {y+12} {x+17} {y+12} {x+17} {y+34}V{y+70}Z", col, 5)
                + c(x, y, 16, skin, 5) + dot(x + 4, y, 2.6) + dot(x + 12, y, 2.6))
    return (man(22, 26, PURPLE, SKIN) + man(50, 32, TEAL, "#B5703C") + man(78, 38, YELLOW, SKIN)
            + man(106, 44, RED, "#8A4B2A"))


def submarine():
    return (tube("M66 34V12H82", STEEL, 7)
            + p("M46 52V38C46 33 50 31 54 31H76C82 31 84 35 84 40V52Z", RED, 5)
            + p("M100 77L122 54V100Z", RED, 5)
            + p("M8 77C8 56 28 46 56 46C86 46 104 60 112 77C104 94 86 108 56 108C28 108 8 98 8 77Z", ORANGE, 9)
            + c(32, 74, 10, "#6FE3FF", 4) + c(58, 74, 10, "#6FE3FF", 4) + c(84, 74, 10, "#6FE3FF", 4)
            + line("M32 95H80", YELLOW, 6))


def bread():
    loaf = "M40 34C40 18 112 18 118 40C120 50 114 54 112 56V98C112 102 110 104 106 104H44Z"
    face = "M10 50C6 30 26 24 42 24C58 24 78 30 74 50C73 56 70 57 68 59V102C68 106 66 108 62 108H22C18 108 16 106 16 102V59C14 57 11 56 10 50Z"
    return (p(loaf, "#E08A35", 7)
            + line("M84 32L92 44M101 34L107 45", "#FFD08A", 6)
            + p(face, "#E08A35", 0)
            + flat("M19 49C17 38 30 33 42 33C54 33 67 38 65 49C64 53 59 54 59 58V99H25V58C25 54 20 53 19 49Z", "#FFE9B0")
            + eye(33, 64, 5) + eye(51, 64, 5) + line("M37 78H47", INK, 4)
            + dot(28, 75, 3.5, PINK) + dot(56, 75, 3.5, PINK))


def sock():
    s = "M46 10H92V66C92 78 84 84 76 90L50 110C36 120 14 112 14 94C14 84 22 78 30 74C42 68 46 64 46 54Z"
    return (p(s, PINK, 7)
            + clip(s, line("M40 40H98", YELLOW, 11) + line("M40 62H98", TEAL, 11)
                   + c(22, 106, 24, PURPLE, 0) + c(96, 84, 17, PURPLE, 0))
            + line(s)
            + r(40, 6, 58, 20, 7, WHITE, 5)
            + line("M56 14V18M69 14V18M82 14V18", "#9FB0DC", 4))


def dragon():
    return (p("M70 34C74 18 88 8 104 6C100 18 98 28 94 42Z", YELLOW, 4)
            + p("M96 44L122 40L110 60L124 72L108 82L116 100L96 98Z", ORANGE, 4)
            + p("M54 118C58 104 58 98 54 92C40 96 16 96 10 84C6 74 10 62 24 60C36 58 40 50 46 42C56 28 82 26 96 42C110 58 108 90 106 118Z", GREEN, 8)
            + p("M46 42C44 28 52 16 64 12C64 24 68 30 70 36Z", YELLOW, 4)
            + c(66, 58, 11, WHITE, 0) + dot(63, 60, 5)
            + line("M52 44L78 50")
            + dot(22, 70, 3.5)
            + p("M22 84L28 96L34 84Z", WHITE, 0) + p("M40 83L45 94L51 79Z", WHITE, 0)
            + line("M11 84C28 86 44 84 56 76")
            + p("M80 118C82 104 82 96 78 88C90 84 100 94 98 118Z", "#FFE9B0", 0))


def printer():   # paper jam, error light
    return (p("M34 50V8H80L94 22V50Z", WHITE, 5)
            + line("M46 24H70M46 36H82", BLUE, 6)
            + r(8, 44, 112, 50, 12, PURPLE, 7)
            + dot(102, 58, 6, RED) + dot(86, 58, 5, YELLOW)
            + r(24, 70, 80, 12, 5, INK, 0, o=False)
            + p("M32 76H96L92 90L98 102L90 120L78 113L66 121L54 113L42 120L30 104L36 92Z", WHITE, 0)
            + line("M46 90L58 98L50 106M80 88L70 98L80 106", ORANGE, 6))


def cat():   # unimpressed
    return (p("M16 62L18 10L50 30H78L110 10L112 62C116 96 94 116 64 116C34 116 12 96 16 62Z", ORANGE, 8)
            + flat("M26 38L27 24L39 32Z", PINK) + flat("M102 38L101 24L89 32Z", PINK)
            + line("M64 34V44M54 34V39M74 34V39", "#B8480F", 6)
            + tired_eye(40, 62, 16, "#D8FF6B", "#D9701C") + tired_eye(88, 62, 16, "#D8FF6B", "#D9701C")
            + e(64, 94, 24, 15, WHITE, 0, o=False)
            + p("M57 82H71L64 90Z", PINK, 0)
            + line("M64 90V99M54 100H74")
            + line("M4 80L24 84M4 100L24 96M124 80L104 84M124 100L104 96", INK, 4))


# --------------------------------------------------------------- genres 20-39
def simulator():
    return (c(64, 64, 56, BLUE, 0)
            + line("M109 64A45 45 0 0 1 64 109", darker(BLUE), 15)
            + line("M20 58A44 44 0 0 1 50 22", "#A9D6FF", 7)
            + line("M64 8A56 56 0 1 1 63.9 8Z")
            + c(64, 64, 36, "#E9F6FF", 0)
            + clip("M64 28A36 36 0 1 1 63.9 28Z", tube("M20 60H108M64 60V110", BLUE, 9))
            + line("M64 28A36 36 0 1 1 63.9 28Z")
            + c(64, 62, 16, YELLOW, 4))


def tycoon():   # big hat, two coins
    return (r(30, 104, 60, 17, 8, YELLOW, 4) + r(38, 88, 60, 17, 8, YELLOW, 4)
            + p("M28 66L22 8C40 0 88 0 106 8L100 66Z", PURPLE, 9)
            + p("M26 48L28 66H100L102 48Z", RED, 0)
            + e(64, 70, 58, 12, PURPLE, 4))


def survivors():
    return (r(6, 96, 116, 20, 9, BROWN, 5, (14, 64, 106)) + r(6, 96, 116, 20, 9, BROWN, 5, (-14, 64, 106))
            + p("M66 4C70 26 100 38 100 70C100 92 84 102 64 102C44 102 28 92 28 70C28 54 38 48 40 34C48 38 52 44 52 50C62 40 68 24 66 4Z", RED, 7)
            + p("M66 48C68 60 82 66 82 80C82 92 74 97 64 97C54 97 46 92 46 80C46 68 62 64 66 48Z", YELLOW, 0))


def clicker_genre():   # a cursor clicking a cursor
    def arrow(x, y, k, col, shade):
        pts = ((0, 0), (86, 66), (48, 72), (70, 106), (50, 118), (30, 84), (0, 108))
        return poly([(x + a * k, y + b * k) for a, b in pts], col, shade)
    return arrow(4, 4, .68, "#FF5FB0", 0) + arrow(44, 34, .76, YELLOW, 7)


def souls():
    return (p("M64 8C98 8 118 30 118 58C118 76 110 86 98 92V118H30V92C18 86 10 76 10 58C10 30 30 8 64 8Z", "#F4EEFF", 8)
            + e(41, 62, 16, 18, PURPLE, 0) + e(87, 62, 16, 18, PURPLE, 0)
            + flat("M64 76L73 92H55Z", INK)
            + line("M52 104V118M76 104V118", INK, 6))


def manager():
    return (tube("M44 34V18H84V34", ORANGE, 8)
            + r(8, 32, 112, 82, 14, BROWN, 8)
            + line("M8 68H120", INK, 6)
            + r(50, 56, 28, 26, 5, YELLOW, 4))


def royale():
    return (p("M16 108L8 34L38 60L64 14L90 60L120 34L112 108Z", YELLOW, 7)
            + c(8, 32, 9, RED, 0) + c(64, 14, 10, RED, 0) + c(120, 32, 9, RED, 0)
            + p("M16 110L14 90H114L112 110Z", PURPLE, 0))


def story():
    return (p("M6 30H122V112H6Z", RED, 5)
            + p("M64 32C50 18 30 16 14 20V100C30 96 50 98 64 110Z", WHITE, 0)
            + p("M64 32C78 18 98 16 114 20V100C98 96 78 98 64 110Z", "#CFE0FF", 0)
            + line("M28 42C36 41 44 43 50 47M28 62C36 61 44 63 50 67", BLUE, 8)
            + p("M82 17H104V66L93 54L82 66Z", ORANGE, 0))


def defence():
    s = "M64 6C78 18 96 22 114 22C116 66 104 102 64 122C24 102 12 66 14 22C32 22 50 18 64 6Z"
    return (p(s, BLUE, 0)
            + clip(s, flat("M64 0H128V64H64Z", WHITE) + flat("M0 64H64V128H0Z", WHITE)
                   + flat("M64 64H128V128H64Z", darker(BLUE)))
            + line("M64 8V120M15 62H113") + line(s))


def factory():
    return (c(56, 12, 12, WHITE, 0) + c(36, 16, 11, WHITE, 0)
            + r(14, 28, 24, 70, 2, RED, 5)
            + p("M8 116V68H42V48L74 68V48L118 72V116Z", ORANGE, 7)
            + r(22, 82, 20, 17, 1, YELLOW, 0) + r(54, 82, 20, 17, 1, YELLOW, 0) + r(86, 82, 20, 17, 1, YELLOW, 0))


def quest():
    return turn(45, p("M50 86V14L64 -4L78 14V86Z", "#E6EFFF", 0) + flat("M64 2L75 16V84H64Z", "#8FB0EE")
                + r(56, 90, 16, 28, 5, PURPLE, 0) + r(30, 78, 68, 17, 8, YELLOW, 0) + c(64, 122, 11, RED, 0))


def together():
    return (p("M56 116V92C56 62 120 62 120 92V116Z", BLUE, 6) + c(88, 42, 21, SKIN, 5)
            + p("M8 116V96C8 64 76 64 76 96V116Z", PINK, 7) + c(42, 42, 23, "#B5703C", 6))


def roguelike():   # rolled a one
    return turn(12, r(14, 14, 100, 100, 22, RED, 0)
                + line("M104 44V88C104 98 98 104 88 104H44", darker(RED), 11)
                + line("M27 48V38C27 31 31 27 38 27H48", "#FF9AA5", 7)
                + dot(62, 62, 18, WHITE))


def shift():
    return (tube("M34 104L24 118M94 104L104 118", RED, 9)
            + e(28, 24, 20, 14, YELLOW, 0, (-40, 28, 24)) + e(100, 24, 20, 14, YELLOW, 0, (40, 100, 24))
            + c(64, 66, 50, RED, 0) + c(64, 66, 35, WHITE, 6)
            + line("M64 44V67L79 77", INK, 8))


def legends():
    return (tube("M36 24H12C12 50 24 60 42 60M92 24H116C116 50 104 60 86 60", ORANGE, 8)
            + p("M56 70H72V98H56Z", ORANGE, 0)
            + p("M32 10H96V44C96 68 82 80 64 80C46 80 32 68 32 44Z", YELLOW, 8)
            + r(30, 96, 68, 22, 5, PURPLE, 5)
            + shine("M46 24V44", 8))


def dating():
    return (p("M64 116C20 84 6 62 8 40C10 14 46 4 64 34C82 4 118 14 120 40C122 62 108 84 64 116Z", "#FF3F7F", 9)
            + shine("M24 44C24 34 30 28 38 28", 10))


def prologue():   # barely begun
    return (tube("M64 112C64 90 64 72 64 56", GREEN, 10)
            + p("M62 62C30 66 10 48 8 18C40 14 62 30 62 62Z", GREEN, 7)
            + p("M66 48C66 20 88 6 120 10C120 38 98 54 66 48Z", "#A6EE3C", 7)
            + p("M18 118C22 92 106 92 110 118Z", BROWN, 5))


def online():
    disc = "M64 8A56 56 0 1 1 63.9 8Z"
    return (p(disc, BLUE, 0)
            + clip(disc, line("M112 34A56 56 0 0 1 30 114", darker(BLUE), 12)
                   + flat("M8 40C20 8 60 4 66 18C70 32 48 34 50 48C52 62 28 72 6 62Z", GREEN)
                   + flat("M74 50C86 36 122 44 124 60C122 80 100 84 88 76C78 70 68 58 74 50Z", GREEN)
                   + flat("M50 128C46 112 66 104 78 110L84 128Z", GREEN))
            + line(disc)
            + tube("M4 80C30 112 104 84 122 38", YELLOW, 7)
            + c(121, 38, 11, RED, 0))


PIX = ["..X....X..",
       "..XX..XX..",
       ".XXXXXXXX.",
       "XXXWWWWXXX",
       "XXXWIIWXXX",
       "XXXWIIWXXX",
       "XXXXXXXXXX",
       "XX.XXXX.XX",
       "XX.X..X.XX"]


def demake():
    u, back, front = 12, "", ""
    for y, row in enumerate(PIX):
        for x, ch in enumerate(row):
            if ch == ".":
                continue
            col = {"W": WHITE, "I": INK}.get(ch, "#4BE37A" if x + y < 11 else "#22A886")
            sq = f'<rect x="{x*u-.3}" y="{y*u-.3}" width="{u+.6}" height="{u+.6}"'
            back += sq + f' fill="none" stroke="{INK}" stroke-width="@S+0.1@" stroke-linejoin="miter"/>'
            front += sq + f' fill="{col}"/>'
    return back + front


def evolved():   # the Demake critter again, with rounder corners and a tiny hat
    return (tube("M34 34L26 14M94 34L102 14", PINK, 9)
            + p("M4 78C4 44 28 26 64 26C100 26 124 44 124 78V108C124 116 106 116 106 108V96H92V108C92 116 78 116 78 108V96H50V108C50 116 36 116 36 108V96H22V108C22 116 4 116 4 108Z", PINK, 8)
            + c(64, 62, 21, WHITE, 0) + dot(64, 63, 10)
            + p("M48 26V4H80V26Z", YELLOW, 0) + line("M38 27H90", INK, "@S+3@"))


# ----------------------------------------------------------- store + upgrades
def gear(cx, cy, teeth, tip, root, first, fill):
    """Teeth are wide at the foot and narrow at the tip; `first` is the angle of one of them."""
    pts, step = [], 360 / teeth
    for i in range(teeth):
        for off, rad in ((-.31, root), (-.19, tip), (.19, tip), (.31, root)):
            a = math.radians(first + (i + off) * step)
            pts.append((cx + rad * math.cos(a), cy + rad * math.sin(a)))
    return poly(pts, fill, 0)


def logo():   # two gears in black and white: a big one and a small one that fits into it
    art = (gear(48, 48, 8, 48, 37, 45, WHITE) + c(48, 48, 13, "#000000", 0)
           + gear(97, 97, 6, 39, 28, 15, "#000000") + c(97, 97, 10, WHITE, 0))
    return art.replace(INK, "#000000")


def steam():   # behind games that fly to the store
    cloud = ("M30 82C10 82 2 66 8 52C12 42 22 38 30 40C32 20 48 8 66 10C82 12 92 22 95 36"
             "C112 34 124 46 122 62C120 76 110 82 98 82Z")
    return (tube("M14 107C32 97 50 115 70 105C80 100 88 102 94 105", YELLOW, 10)
            + tube("M58 130C74 121 90 138 112 127", TEAL, 10)
            + p(cloud, "#8FE9FF", 0)
            + clip(cloud, c(104, 92, 44, PURPLE, 0, False) + c(62, 100, 40, PINK, 0, False)
                   + c(20, 92, 30, "#FF9ED2", 0, False))
            + line(cloud)
            + shine("M44 36C46 28 54 23 62 23", 7))


def last_game():   # nobody came; the one flower has wilted
    return (p("M8 110V52C8 26 26 8 48 8C70 8 88 26 88 52V110Z", STEEL, 8)
            + flat("M27 38H39V50H51V62H39V74H27V62H15V50H27Z", INK)
            + c(66, 48, 7, RED, 0) + c(66, 68, 7, YELLOW, 0)
            + tube("M100 104C96 76 104 58 114 66", GREEN, 5)
            + p("M104 68C98 86 106 92 113 86C120 92 130 84 122 68C116 60 108 60 104 68Z", PINK, 4)
            + p("M2 118C2 102 14 96 26 100C36 92 50 94 58 100C72 92 86 94 96 100C112 94 124 104 124 118Z", GREEN, 5))


def _robot(col, antenna):
    return (tube("M64 28V14", STEEL, 5) + c(64, 11, 9, antenna, 3)
            + r(6, 48, 18, 28, 6, ORANGE, 4) + r(104, 48, 18, 28, 6, ORANGE, 4)
            + r(18, 26, 92, 68, 18, col, 7)
            + r(30, 40, 68, 40, 12, "#2A2150", 0))


def agent():
    return (r(38, 88, 52, 32, 8, STEEL, 5) + _robot(TEAL, RED)
            + line("M50 50L40 60L50 70M78 50L88 60L78 70M68 48L60 72", "#7CFFB2", 6))


def faster():
    pins = tube("M40 8V120M64 8V120M88 8V120M8 40H120M8 64H120M8 88H120", STEEL, 6)
    return (pins + r(22, 22, 84, 84, 12, PURPLE, 7)
            + p("M76 6L30 70H58L48 122L100 52H70Z", YELLOW, 6))


def manager_agent():   # tie, coffee, half-closed eyes, no tasks
    return (p("M14 126C14 102 32 88 64 88C96 88 114 102 114 126Z", "#3B4FC4", 5)
            + p("M42 90L64 126L86 90Z", WHITE, 0)
            + _robot(PINK, YELLOW)
            + flat("M38 58H58A10 10 0 0 1 38 58ZM70 58H90A10 10 0 0 1 70 58Z", "#7CFFB2")
            + p("M56 94H72L68 104L74 126H54L60 104Z", RED, 0)
            + tube("M112 104H122V116H112", WHITE, 3) + r(90, 98, 24, 28, 4, WHITE, 4))


def reuse():
    a = "M16 58C18 30 40 12 66 12C80 12 92 17 100 25L112 13V53H72L85 40C80 35 74 32 66 32C50 32 39 42 37 58Z"
    b = "M112 70C110 98 88 116 62 116C48 116 36 111 28 103L16 115V75H56L43 88C48 93 54 96 62 96C78 96 89 86 91 70Z"
    return p(a, GREEN, 5) + p(b, BLUE, 5)


def players():
    return (tube("M64 34C64 20 76 24 76 8", STEEL, 5)
            + p("M34 32H94C110 32 118 50 122 78C126 104 104 110 92 92L86 84H42L36 92C24 110 2 104 6 78C10 50 18 32 34 32Z", PURPLE, 8)
            + p("M34 44H44V52H52V62H44V70H34V62H26V52H34Z", WHITE, 0)
            + dot(90, 45, 6.5, YELLOW) + dot(102, 57, 6.5, RED) + dot(90, 69, 6.5, GREEN) + dot(78, 57, 6.5, TEAL))


def reviews():   # it was fine
    d = "M64 6L81 44L122 48L91 76L100 116L64 95L28 116L37 76L6 48L47 44Z"
    return p(d, YELLOW, 7) + eye(52, 62, 6) + eye(76, 62, 6) + line("M54 79H74")


ICONS = [
    tax, goose, lawn, dungeon, elevator, potato, wizard, parking,
    zombie, cube, office, clicker, farm, queue, submarine, bread,
    sock, dragon, printer, cat, simulator, tycoon, survivors, clicker_genre,
    souls, manager, royale, story, defence, factory, quest, together,
    roguelike, shift, legends, dating, prologue, online, demake, evolved,
    logo, last_game, agent, faster, manager_agent, reuse, players, reviews,
] + NOUNS2 + GENRES2 + [steam]
