using OffDuty.Play;
using UnityEngine;

namespace OffDuty.Game
{
    public sealed class CartSigns
    {
        private const string Orange = "#FF742B", Blue = "#2372DA", Milk = "#FFF1CF", Ink = "#15494F";
        public Transform Pad { get; }
        public Transform Brake { get; }
        private readonly Transform padSign, brakeSign;

        internal CartSigns(Floor16 floor)
        {
            Pad = Floor16.Group(floor.Cart, "Grooved pad");
            Brake = Floor16.Group(floor.Cart, "Foot brake");
            Pad.gameObject.SetActive(false);
            Brake.gameObject.SetActive(false);

            floor.Detail(Pad, "Rubber", new Vector3(0, .312f, .045f), new Vector3(.8f, .022f, 1.06f), Orange);
            for (int i = -4; i <= 4; ++i)
                floor.Detail(Pad, "Rib", new Vector3(0, .328f, .045f + i * .109f),
                    new Vector3(.756f, .012f, .031f), "#FFB43A");
            padSign = Sign(floor, Pad, Orange);
            for (int row = -1; row <= 1; row += 2)
            for (int x = -1; x <= 1; ++x)
            {
                var line = floor.Detail(padSign, "Ripple", new Vector3(x * .033f, row * .022f, -.012f),
                    new Vector3(.04f, .011f, .005f), Milk);
                line.localRotation = Quaternion.Euler(0, 0, x == 0 ? 25 : -25);
            }

            floor.Detail(Brake, "Hinge", new Vector3(.264f, .155f, -.505f),
                new Vector3(.09f, .076f, .244f), Ink);
            var pedal = floor.Detail(Brake, "Pedal", new Vector3(.264f, .158f, -.628f),
                new Vector3(.19f, .045f, .158f), Blue);
            pedal.localRotation = Quaternion.Euler(-14, 0, 0);
            brakeSign = Sign(floor, Brake, Blue);
            var sole = floor.Detail(brakeSign, "Toe", new Vector3(.005f, .017f, -.012f),
                new Vector3(.047f, .046f, .005f), Milk);
            sole.localRotation = Quaternion.Euler(0, 0, -19);
            floor.Detail(brakeSign, "Heel", new Vector3(-.011f, -.026f, -.012f),
                new Vector3(.032f, .023f, .005f), Milk);
        }

        private static Transform Sign(Floor16 floor, Transform parent, string colour)
        {
            var sign = Floor16.Group(parent, "Handle tag");
            sign.localPosition = new Vector3(0, .956f, -(float)CartBody.HandleOffset - .03f);
            sign.localRotation = Quaternion.Euler(18, 0, 0);
            floor.Detail(sign, "Clip", new Vector3(0, .058f, 0), new Vector3(.04f, .05f, .016f), Ink);
            floor.Detail(sign, "Edge", new Vector3(0, 0, .006f), new Vector3(.171f, .125f, .014f), Milk);
            floor.Detail(sign, "Enamel", Vector3.zero, new Vector3(.155f, .109f, .018f), colour);
            return sign;
        }

        internal void Show(string gear)
        {
            Pad.gameObject.SetActive(gear == "P");
            Brake.gameObject.SetActive(gear == "K");
        }

        internal void Align(float height)
        {
            padSign.localPosition = brakeSign.localPosition = new Vector3(0, height - .082f,
                -(float)CartBody.HandleOffset - .03f);
        }
    }
}
