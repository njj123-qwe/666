using System;

namespace OffDuty.Desktop
{
    public sealed partial class OfficeScene
    {
        private static void PrintRoom(OfficeMesh t)
        {
            t.SoftBox(0,.071,0,5.08,.14,2.01,0x443746);
            t.SoftBox(0,.42,0,5.164,.632,2.11,0x497776);
            t.SoftBox(0,.757,0,5.193,.064,2.183,0xd78f55);
            for (int s=-1; s<=1; s+=2)
            {
                var bank = t.Place(0,0,s*1.065,s==1 ? 0 : Math.PI);
                for (int i=0; i<8; ++i)
                {
                    double x=(i-3.5)*.636;
                    bank.Panel(x,.421,0,.62,.594,0xdcbf9f,0xb2907d);
                    bank.Panel(x,.592,.001,.207,.061,0x646263);
                    bank.Panel(x,.594,.003,.167,.033,0xedd5af);
                    bank.Box(x,.48,.015,.154,.024,.027,0x3f454e);
                }
            }
            var machine = t.Place(-.082,.789,.341);
            machine.Contact(.011,.003,.019,1.173,.71,.89);
            machine.SoftBox(0,.218,0,1.475,.436,.912,0xdad7c3,.049);
            machine.SoftBox(0,.489,-.206,1.396,.152,.429,0x445861);
            machine.SoftBox(0,.628,-.009,1.492,.143,.922,0xf4ddc4,.041);
            machine.SoftBox(-.148,.737,.051,.985,.084,.625,0x4a6060,.037);
            machine.Box(-.148,.793,.083,.614,.029,.422,Ivory);
            machine.Panel(-.077,.30,.458,.923,.166,0x19373e,0x3f5355);
            machine.Panel(-.077,.064,.459,.823,.019,0x778387);
            machine.Panel(-.077,.159,.459,.823,.024,0x7f8882);
            machine.SoftBox(-.12,.241,.494,.662,.043,.284,0x2a4550);
            machine.Box(-.10,.277,.522,.49,.024,.219,0xffefcf);
            machine.Box(.521,.604,.467,.366,.149,.112,0x243849);
            machine.Panel(.444,.611,.526,.161,.084,0x7de3ca);
            machine.Disk(.637,.61,.526,.032,.032,0xf78839);
            for (int i=0; i<3; ++i)
            {
                machine.Box(.484,.289+i*.046,.459,.066,.016,.014,Mugs[i]);
                Papers(t.Place(-1.653+.314*i,.79,.682,.106*i),i+1);
            }
            Plant(t.Place(-2.202,.79,.07),.854,0);
            Binders(t.Place(1.09,.79,.567),1);
            Binders(t.Place(1.42,.79,.567),4);
            Pencils(t.Place(1.996,.79,.579),2);
            // Cork pinboard, spare paper and a punch.
            var board=t.Place(1.54,1.324,-.24);
            board.SoftBox(0,0,0,1.461,1.069,.102,0x735744,.036);
            board.Panel(0,0,.053,1.369,.977,0xbe8757,0xd29556);
            for (int i=0; i<5; ++i)
            {
                var note=board.Place(-.477+i*.228,.188-(i%2)*.338,.062+.003*i).Tilt(i*.042-.08);
                note.Panel(0,0,0,.259,.297,i%3==0 ? 0xffc258 : Ivory);
                for (int j=0; j<3; ++j) note.Panel(-.021,.067-j*.049,.002,.148,.014,0xaa8169);
                note.Disk(0,.115,.005,.021,.021,i%2==0?0xc45538:0x295662,8);
            }
        }

        private static void MeetingRoom(OfficeMesh t)
        {
            // The chairs, table and whiteboard all stay within the meeting footprint.
            t.SoftBox(0,.383,0,3.54,.70,.41,0x4e5053);
            t.SoftBox(0,.045,0,4.417,.09,.844,0x56434a);
            t.SoftBox(0,.726,0,5.481,.075,1.103,0x6c4033,.09);
            t.SoftBox(0,.779,0,5.604,.043,1.155,0xf8c07e,.111);
            t.Tile(0,.803,0,3.021,.33,0x34615f);
            for (int s=-1; s<=1; s+=2)
            for (int i=0; i<5; ++i)
            {
                double x=(i-2)*1.045;
                var side=t.Place(x,0,0,s==1?0:Math.PI);
                side.Contact(0,.805,.305,.317,.178,.54);
                var seat=side.Place(0,0,.798,Math.PI+(i%2==0?.096:-.093)).Scale(.91,1,.881);
                seat.Kit("PR_Chair",p=>p.Material=="Teal" ? (i%2==0?0x34716c:0x2e8880) : -1);
                if (i%2==0) side.Place(0,.801,.315,.13*s).Kit("PR_Laptop");
                else
                {
                    var sheet=side.Place(0,.801,.361,.114*i);
                    sheet.Tile(0,.001,0,.293,.221,Ivory);
                    sheet.Box(.061,.007,.084,.139,.014,.013,0x214a55);
                }
                Cup(side.Place(.298,.801,.376),Mugs[(i+2)%Mugs.Length]);
            }
            var board = t.Place(0,1.741,-1.043);
            board.SoftBox(0,0,0,3.155,1.154,.1,0x215157,.034);
            board.Panel(0,0,.052,3.062,1.05,0xf8edcf,0xd9ded0);
            board.Box(0,-.564,.066,3.16,.045,.147,0x5c7478);
            for (int s=-1; s<=1; s+=2)
            {
                board.Box(1.469*s,-1.14,0,.045,1.161,.057,0x49555a);
                board.Box(1.469*s,.648,0,.027,1.252,.036,0x6b6660);
            }
            board.Panel(-.634,.371,.059,1.24,.037,0x456567);
            board.Panel(-.818,.276,.059,.865,.022,0xd48351);
            board.Panel(-.634,-.338,.059,1.246,.017,0x386677);
            for (int i=0; i<6; ++i)
            {
                double h=.133+.071*i-.136*(i%2);
                board.Panel(-1.156+i*.206,h*.5-.338,.066,.102,h,i<4?0x408482:0xf29848);
                board.Place(.42+.324*(i%3),.213-.35*(i/3),.062).Tilt(i*.02-.067)
                    .Panel(0,0,0,.241,.221,i%3==0?0xffba57:i%3==1?0xf78e71:0x7ccbc0);
            }
        }
    }
}
