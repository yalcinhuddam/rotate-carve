namespace RotateCarve
{
    // Portrait board coordinates, measured from the top left. Every load gets fresh arms.
    public static class Campaign
    {
        public sealed class Stage
        {
            public readonly string Name, Prompt;
            public readonly int Ice;
            readonly (int x, int y, int radius, int degrees)[] layout;
            readonly (int index, int blades) group;

            public Stage(string name, string prompt, int ice,
                params (int x, int y, int radius, int degrees)[] layout)
                : this(name, prompt, ice, (-1, 1), layout) { }

            public Stage(string name, string prompt, int ice, (int index, int blades) group,
                params (int x, int y, int radius, int degrees)[] layout)
            {
                this.group = group;
                Name = name;
                Prompt = prompt;
                Ice = ice;
                this.layout = layout;
            }

            public Board.Arm[] CreateArms()
            {
                var arms = new Board.Arm[layout.Length];
                for (int i = 0; i < arms.Length; i++)
                {
                    var p = layout[i];
                    arms[i] = new Board.Arm(p.x, p.y, p.radius, p.degrees, i == group.index ? group.blades : 1);
                }
                return arms;
            }
        }

        static readonly Stage[] stages =
        {
            new("İki büyük daire", "İki kazıyıcıyı da birer tur döndür.", -1,
                (160,206,147,45), (160,515,147,-135)),
            new("Küçük ada", "İstediğin koldan başla.", -1,
                (139,202,132,35), (261,353,48,-148), (158,539,151,-37)),
            new("İlk temas", "Ortaya yer açmak için dıştaki kolları döndür.", -1,
                (160,185,137,95), (96,359,89,175), (224,359,89,-180),
                (160,533,137,-95)),
            new("Yarım bırak", "Bir kolu biraz çevirip bırak.", -1,
                (86,131,77,75), (232,129,75,155), (158,298,149,-65),
                (84,461,75,-95), (232,456,75,-175), (101,574,92,100),
                (219,578,88,-100)),
            new("İkili kazıyıcı", "İki uç birlikte döner. Yarım tur yeter.", -1, (index: 4, blades: 2),
                (102,157,92,30), (221,156,91,-145), (90,287,80,-65),
                (241,274,71,-100), (161,441,151,-50), (88,607,78,-165),
                (237,610,75,-165)),
            new("Beşli döngü", "Üstteki beş koldan birini yana çek.", -1,
                (99,154,91,0), (223,141,78,115), (82,274,74,-65),
                (237,239,64,65), (181,357,111,-110), (83,441,75,40),
                (235,478,66,60), (100,573,92,-105), (225,589,76,-165)),
            new("Önce yer aç", "Bir kolu yana çekip komşusuna yer aç.", -1,
                (160,169,153,90), (83,341,76,120), (237,329,76,-115),
                (83,453,76,-25), (226,440,87,-80), (86,565,79,30),
                (226,557,87,-180)),
            new("Buz ve üç kol", "Buzu kır. Üçlü kazıyıcı 120° döner.", 0, (index: 4, blades: 3),
                (99,142,85,-45), (209,147,90,55), (89,279,75,-175),
                (237,257,62,75), (181,353,93,5), (87,436,73,-65),
                (235,451,64,125), (103,554,89,-95), (214,558,85,-55)),
            new("Dört düğüm", "Buzu kır, sonra birbirini tutan çiftleri çöz.", 5,
                (92,126,76,130), (228,126,76,50), (87,222,73,-35),
                (233,222,73,150), (93,316,75,65), (227,316,75,120),
                (93,410,75,55), (227,410,75,-40), (87,504,73,95),
                (233,504,73,75), (92,600,76,-65), (228,600,76,-100)),
            new("Dörtlü kazıyıcı", "Önce altı aç. Dörtlüye 90° yeter.", 2, (index: 2, blades: 4),
                (89,142,82,-25), (231,142,82,75), (160,302,148,-26),
                (102,458,94,1), (218,458,94,120), (160,569,106,-116)),
            new("Karşı akış", "Ortadaki iki kol aynı geçidi paylaşıyor.", -1,
                (91,186,78,35), (215,183,96,-80), (160,313,88,35),
                (161,429,88,-120), (106,558,96,-30), (240,551,64,140)),
            new("Dar köşe", "Buzu kırınca üst köşelere yer aç.", 4,
                (88,161,78,120), (221,141,70,140), (75,283,64,-55),
                (210,268,88,-80), (161,378,88,105), (90,478,78,105),
                (243,454,64,-85), (80,582,64,50), (210,581,96,-160)),
            new("Çifte çıkış", "İki farklı başlangıç buzu kırabilir.", 2,
                (96,176,88,55), (233,172,70,-170), (160,297,96,-75),
                (98,410,88,-15), (239,416,64,-95), (88,561,78,90),
                (216,550,96,135)),
            new("Çapraz geçiş", "Altı çift birbirinin yolunu kapatıyor.", -1,
                (76,139,64,100), (175,127,54,45), (256,166,50,125),
                (119,217,54,-70), (229,254,70,-45), (70,303,54,50),
                (152,331,50,-130), (247,383,64,-145), (86,402,70,110),
                (178,465,64,10), (255,519,54,-155), (88,509,64,-65),
                (111,607,70,-10), (218,610,64,155)),
            new("Buzlu merkez", "İlk tam tur için komşu kollardan birini yana çek.", 4,
                (92,146,78,20), (235,156,70,-155), (82,261,70,-40),
                (211,267,88,175), (157,368,78,100), (83,463,70,-95),
                (227,459,78,85), (104,575,88,-120), (240,576,64,-175))
        };

        // Zero-based indices of the first full turn shown in the tutorial.
        public static int GuideArm(int level) => level switch
        {
            0 or 1 or 2 => 0,
            3 => 5,
            7 => 7,
            _ => -1
        };

        public static int Count => stages.Length;
        public static Stage Get(int index) => stages[index];
    }
}
