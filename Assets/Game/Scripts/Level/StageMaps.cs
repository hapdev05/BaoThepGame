// Ban do cac man. Moi ky tu la 1 o; xem bang ky hieu trong StageDefs.cs (Legend + TileDef cua tung man).
// Sua truc tiep cac chuoi duoi day de thiet ke lai man (cac dong nen cung do dai).
namespace BaoThep
{
    public static class StageMaps
    {
        public static readonly string[] Jungle =
        {
            ".&....&...&...........&..........&...............&......&........&.....5...&..............",
            "&*&..&*&.&*&.......1.r*&........&*&........2....&*&.t..&*&.....3&*&t......&*&.............",
            ".|....|...|.........===..........|t..............|====..|........|.M.......|..............",
            ".|P...|...|.r.....s...|..t..==...BB..r.rC...r...s|.....r|t..=....rMM..r.C.r|.s.........Z..",
            "gGGgGGgGGgGGgGbbbGgGGgGGgGG....GGgGGgGGgGbbbbbbGgGGgGGgGGgG...GgGGgGGgGGgGGgGGgGGgGGgGGgGG",
            "DDDDDDDDDDDDDDWWWDDDDDDDDDD....DDDDDDDDDDWWWWWWDDDDDDDDDDDD...DDDDDDDDDDDDDDDDDDDDDDDDDDDD",
        };

        public static readonly string[] Neon =
        {
            "......................................................................................................................................................",
            "...........................................................................................................5..........................................",
            "....................................................2..........................................4......................................................",
            "........................1..................................k........3.................................................................................",
            ".................................k.......................====.........................................................................................",
            "...........................t...====..........................................................====........t............................................",
            "...................===.....B......................s..b..t.....................t..........................B.....==.....................................",
            "..P...|..p..r.*.s.........BB........n.r..xx.C...gGGgGGgGGgGGg..a..r...r..x..*.B.......C.|.k........r.s..BB..p.......r.n.k.C...|.......|..*..|..Z..|...",
            "gGGgGGgGGgGGgGGgGGg...GGgGGgGGgGGgGGgGGgGGgGGg..DDDDDDDDDDDDDGGgGGgGGgGGgGGgGGgGG...gGGgGGgGGgGGgGGgGGgGGgGGgGG..GgGGgGGgGGgGGgGGgGGgGGgGGgGGgGGgGGgGG",
            "DDDDDDDDDDDDDDDDDDD...DDDDDDDDDDDDDDDDDDDDDDDD..DDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD...DDDDDDDDDDDDDDDDDDDDDDDDDDD..DDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD",
        };

        public static readonly string[] IceMountain =
        {
            "...................................................2.........................5..................",
            "...................1...t....k...........................t................3......................",
            ".......................M...===..%r.v.C............====..M.h.....................................",
            "..P.&..l..r...=..c..m.MM..s.i..MMMMMMMM.=..l.r..k...i..MM...C.=..s.&..r.v..k..m....&..o.c...Z.%.",
            "gGGgGGgGGgGGg...GGgGGgGGgGGgGGgDDDDDDDD...gGGgGGgGGgGGgGGgGGg...GGgGGgGGgGGgGGgGGgGGgGGgGGgGGgGG",
            "DDDDDDDDDDDDD^^^DDDDDDDDDDDDDDDDDDDDDDD^^^DDDDDDDDDDDDDDDDDDD^^^DDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD",
        };

        public static readonly string[] IceBase =
        {
            ".i...................i..............................i...........5............i..............",
            "...pp....k........2.k...pp...................pk..4..................pp..........pp..........",
            "........===.........B..........r...kC.......====..............t.............................",
            "..P..l.a...r..=..s.BB..l..t..MMMMMMMM.==..s.....a.t..r...=..l.B...k..rC...s.l............Z..",
            "gGGgGGgGGgGGg...GGgGGgGGgGGgGDDDDDDDD....GgGGgGGgGGgGGgG...GgGGgGGgGGgGGgGGgGGgGGgGGgGGgGGgG",
            "DDDDDDDDDDDDD^^^DDDDDDDDDDDDDDDDDDDDD^^^^DDDDDDDDDDDDDDD^^^DDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD",
        };

        public static readonly string[] Ruins =
        {
            "..................................................................................................................................",
            "...........................................2...............................3.........5............................................",
            ".....................1..........r..............................k................................4.................................",
            ".......................t.......===...........................====........t........................................................",
            "................=......B...............H.s...t..|..k.^r..................B........................................................",
            "..P..|..*..r.L.....%..BB...&.k....C..GGgGGgGGgGGgGGgGGgG.L.r.........C..BB....r.&..s...k.*........r..H..k..C.|...|..%..|....Z...L.",
            "gGGgGGgGGgGGgGG...eGGeGGeGGeGGeGGeG..DDDDDDDDDDDDDDDDDDDGeGGeGGeGG..GgGGgGGgGGgGGgGGgGGgGGg..eGGeGGeGGeGGeGGeGGeGGeGGeGGeGGeGGeGGe",
            "DDDDDDDDDDDDDDDwwwDDDDDDDDDDDDDDDDD^^DDDDDDDDDDDDDDDDDDDDDDDDDDDDDwwDDDDDDDDDDDDDDDDDDDDDDDwwDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD",
        };

        public static readonly string[] Mars =
        {
            "..................................................................................................................................",
            ".............................................2............................3..........................5............................",
            "...................1..............................................k..............................4................................",
            ".....................t..........................................====........t.....................................................",
            ".....................B.............=..c.r..^..k...t.o.r.....................B.....................................................",
            "..P..T....r.%.......BB..s..y..k..C...GGgGGgGGgGGgGGgGGgG....s.T.......r.C..BB..%......r...k..^.y...s....C...c....T..o..T....Z.....",
            "gGGgGGgGGgGGgGG..GgGGgGGgGGgGGgGGg...DDDDDDDDDDDDDDDDDDD..GGgGGgGGgGGgGGgGGgGGgGG..GgGGgGGgGGgGGgGGgGGgGGgGGgGGgGGgGGgGGgGGgGGgGGg",
            "DDDDDDDDDDDDDDDLLdddddddddddddddddLLLDDDDDDDDDDDDDDDDDDDLLdddddddddddddddddddddddLLDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD",
        };

        public static readonly string[] Space =
        {
            "............................................................................................................................................",
            "............................................................................................................................................",
            "....o...................1..o................o3........................o.......2...................o.............5.....4.....................",
            "..........................t.......................k..t.....................t.........................................................Z......",
            "..........................B............==.......gGGgGGg....................B...........................k..t.................................",
            "..P...m...i..r.t..r...s..BB...k..!...==.....m..Bddddddd..r..C.......s.....BB....k..i.r...t..===.....GGgGGgG...r..!.r....C.s.................",
            "gGGgGGgGGgGGgGGg=====gGGgGGgGGgGGgGG......gGGgGGdddddddGGgGGg==..==GGgGGgGGgGGgGGgGGgGGgGGg.....gGGgdddddddGgGGgGGgGGgGGgGGgGGgGGgGGgGGgGGgG",
            "DDDDDDDDDDDDDDDD.....DDDDDDDDDDDDDDD......DDDDDDdddddddDDDDDD......DDDDDDDDDDDDDDDDDDDDDDDD.....DDDDdddddddDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD",
        };
    }
}
