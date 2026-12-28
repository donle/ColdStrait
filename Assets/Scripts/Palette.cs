using UnityEngine;

namespace Strait
{
    public static class Palette
    {
        public static Color Hex(string h) {
            if (!ColorUtility.TryParseHtmlString("#" + h, out var c)) throw new System.FormatException(h);
            return c;
        }
        public static readonly Color Dark=Hex("0D1921"), Ink=Hex("192733"), Panel=Hex("213541"),
            Rib=Hex("354852"), Edge=Hex("627B81"), Silver=Hex("B8C7C5"), Paper=Hex("F3F3DD"),
            Team=Hex("218BA4"), Aqua=Hex("63E4EC"), Enemy=Hex("EF5B42"), Fire=Hex("FF802B"),
            Gold=Hex("F4B341"), Sand=Hex("B19971"), Mint=Hex("96DB91"), Ash=Hex("585D59");
        public static readonly string[] Enamel=("222A2D 3E4849 646F6D 85918B B3B8A8 C8CCB6 25474D 286675 69A09A C69A52 986C40 161E20 8EC6CD FFC780 E05C39 5D634C 898569 784D3E 61755D 273F38 45716A 749580 959689 636561 856E57 B19971 484A46 232426 33393A 8E928C A65343 713E30").Split(' ');
        public static Color Opacity(this Color c,float a) { c.a=a;return c; }
    }
}
