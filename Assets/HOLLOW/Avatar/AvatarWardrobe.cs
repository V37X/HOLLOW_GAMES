using UnityEngine;

namespace HollowLiving.Avatar
{
    public static class AvatarPalette
    {
        public static readonly string[] FabricNames={"Charcoal","Navy","Slate blue","Ivory","Sand","Olive","Burgundy","Teal","Brown","Lilac","White","Rust"};
        public static readonly Color[] Fabric={
            C(32,37,44), C(32,52,86), C(65,105,143), C(224,216,195), C(182,157,118), C(91,105,68),
            C(112,43,59), C(38,109,110), C(105,72,49), C(145,125,169), C(242,240,232), C(158,77,46)
        };
        public static readonly string[] SkinNames={"Porcelain","Light","Medium","Olive","Tan","Deep","Rich"};
        public static readonly Color[] Skin={C(244,209,183),C(224,177,143),C(190,133,94),C(165,123,79),C(143,88,59),C(102,61,41),C(72,42,30)};
        public static readonly string[] HairNames={"Dark brown","Black","Chestnut","Blond","Auburn","Gray","White"};
        public static readonly Color[] Hair={C(62,39,29),C(24,22,24),C(111,64,39),C(191,153,87),C(137,61,36),C(130,129,125),C(220,218,208)};
        public static readonly string[] EyeNames={"Brown","Green","Blue","Hazel","Gray","Amber"};
        public static readonly Color[] Eyes={C(83,53,34),C(57,108,74),C(58,100,151),C(116,100,54),C(106,113,118),C(161,111,49)};
        private static Color C(int r,int g,int b) => new Color(r/255f,g/255f,b/255f);
        public static int Index(int i,int length) => ((i%length)+length)%length;
        public static Color FabricAt(int i) => Fabric[Index(i,Fabric.Length)];
        public static int Nearest(Color c,Color[] colors)
        {
            int best=0; float distance=float.MaxValue;
            for(int i=0;i<colors.Length;i++) {
                Color d=c-colors[i]; float n=d.r*d.r+d.g*d.g+d.b*d.b;
                if(n<distance) { distance=n; best=i; }
            }
            return best;
        }
        public static int NearestSkin(Color c) => Nearest(c,Skin);
    }

    public static class AvatarWardrobe
    {
        public static readonly string[] Tops={"T-shirt","Polo","Button shirt","Sweater","Hoodie","Long sleeve","Vest","Tunic","Henley","Turtleneck","Overshirt"};
        public static readonly string[] Bottoms={"Trousers","Jeans","Chinos","Joggers","Shorts","Skirt","Long skirt","Cargo pants","Pleated skirt","Wide trousers"};
        public static readonly string[] Layers={"None","Jacket","Blazer","Coat","Cardigan","Raincoat","Denim jacket"};
        public static readonly string[] Shoes={"Sneakers","Boots","Loafers","Flats","Sandals","High tops","Hiking boots","Dress shoes"};
        public static readonly string[] Headwear={"None","Cap","Beanie","Brim hat","Beret","Visor"};
        public static readonly string[] Accessories={"None","Glasses","Scarf","Watch","Bag","Necklace","Headphones","Gloves"};
        public static readonly string[] Hairstyles={"Short","Long","Cropped","Bob","Tied back","Curly"};
    }
}