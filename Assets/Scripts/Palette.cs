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
        public static readonly string[] Enamel=("192733 354551 536473 829398 BDC2B7 EDF0D9 08546A 218BA4 47BAC6 F4B341 B86A26 18222B 76E3EC FFD887 DD482B 566352 908A70 8F5641 6E8268 273F38 45716A 749580 9FA7A0 636561 856E57 B19971 434E4E 222528 2D373E 939F93 C34538 772F2D").Split(' ');
        public static Color Opacity(this Color c,float a) { c.a=a;return c; }
    }
}
