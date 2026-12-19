using System;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal sealed partial class ShiftHud
    {
        private const int Coral=0xff846d,Lilac=0xe6bfff;
        private struct FloatPop
        {
            public PlanPoint At;
            public double Height;
            public string Text;
            public int Color, Born, Duration, Floor;
            public bool Big;
        }
        private readonly FloatPop[] pops=new FloatPop[16];
        private int popNext, popLastTick=-1, popLastFloor=-1, popLastCoins;
        private long popRoundId, introRoundId;
        private int introFloor=-1, introStartTick=-999;
        private BossKind introKind;
        private int hitTier=1, hitTierTick=-999;
        private readonly int[] popLastHp=new int[5];

        private void PushPop(PlanPoint at,double height,int floor,string text,int color,int duration,bool big)
        {
            pops[popNext]=new FloatPop
            {
                At=at, Height=height, Floor=floor, Text=text, Color=color,
                Born=state.Tick, Duration=duration, Big=big
            };
            popNext=(popNext+1)%pops.Length;
        }

        private string UpdateLine(StaffKit k)
        {
            if(k.Story==Bulletin.NoSpace && fx.Showdown!=null && fx.Showdown.CampaignStage>0 &&
                player.Floor==0 && fx.Showdown.Floor(0).Boss.Maximum>0 && fx.Showdown.Floor(0).Boss.Alive)
                return Loc.T("EXIT LOCKED — Defeat Floor Boss for Keycard!","绿梯门禁锁死 — 先击倒本关 Boss 夺取门禁卡！");
            if(k.Story==Bulletin.Placed && fx.Showdown!=null)
            {
                for(int i=0;i<fx.Showdown.PropCount;++i)
                {
                    var pr=fx.Showdown.Prop(i);
                    if(pr.Kind==ChaosPropKind.DeliveryCrate && Math.Abs(pr.Target.Y-35.77)<0.05 &&
                        pr.Owner==slot && pr.Born==k.StoryAt-40)
                        return Loc.T("Dropped tool on floor — teammates can grab it!","已共享道具到地面 — 队友走近即可拾取！");
                }
            }
            if(k.Story==Bulletin.CrateLoot && fx.Showdown!=null && fx.Showdown.CampaignStage>0 &&
                (k.HasMod(ComboMod.Overclock) || k.SlipUntil>state.Tick))
                return Loc.T("★ GREED RELIC! +250c & OVERCLOCK — ALARM TRIGGERED!","★ 贪心外快到手！+250 币狂暴加速 — 警报已拉响！");
            return Loc.BulletinText(k.Story,k,fx.Showdown.Floor(player.Floor));
        }

        private void StampNotice()
        {
            if(local==null || local.StampIds==0 || local.StampAt<local.FloorSince) return;
            int age=state.Tick-local.StampAt;
            if(age<0 || age>=134) return;
            int count=StampBook.Size(local.AlbumMask);
            int fresh=StampBook.Size(local.StampIds);
            int entry=0;
            for(int i=0;i<StampBook.Count;++i)
                if((local.StampIds&(1<<i))!=0) entry=i;
            bool promoted=state.Tick-local.GradeAt<125;
            string label=promoted?Loc.T("RANK UP · ","新称号 · ")+Loc.StampGrade(StampBook.Level(local.AlbumMask)):
                fresh==1?Loc.T("NEW · ","新章 · ")+Loc.StampTitle(entry):Loc.T("NEW STAMPS +","新收集 +")+fresh;
            bool hasMods=fx.Showdown!=null && fx.Showdown.Kit(slot).Mods!=ComboMod.None;
            double x=Left,y=Top+(hasMods?84:60);
            if(!options.ReducedMotion && age<12) x-=15*Math.Pow(1-age/12.0,2);
            Glass(x,y,212,48,Deep,11,.90,Gold);
            Box(x+7,y+8,4,32,Gold,2);
            Type(label,x+18,y+16,15,Gold,0,limit:186);
            Key("B",x+28,y+35,22,16,Paper);
            Type(Loc.T("Book","收藏册"),x+45,y+35,13,Paper,0,bold:false);
            Type(count+"/"+StampBook.Count,x+200,y+35,14,White,1);
        }

        private void ShiftTools(bool practice)
        {
            var k=fx.Showdown.Kit(slot);
            var room=fx.Showdown.Floor(player.Floor);
            bool playingOnline=local!=null && local.Room!=null;
            bool busy=state.VoteRemaining>0 || state.HoldTicks>0 || player.RecoveryTicks>0 || voteNotice.Length>0;
            BigEventOverlay();
            OvertimeLockdownOverlay();
            ImpactFlash(k,room);
            FloatingPopups(k,room);
            BossIntroSplash(room);
            ModStrip(k);
            StyleRankBadge(k);
            FirstDayGuide(k,room);
            ChaosStatusOverlay(k);
            ExitBetrayalWarning();
            BurnoutOverlays(k);
            HotPotatoAndVipBadges();
            EmoteBubbles();
            ProximityVoiceOverlays();
            if(!busy) CorporateImToast(practice);
            if(local!=null && local.EmoteWheelOpen) DrawEmoteWheel();
            if(!busy)
            {
                double eventH=BigEventBanner(centerFeedback?44:0);
                double questH=CampaignQuestBanner(room,(centerFeedback?44:0)+(int)eventH,eventH>0);
                bool fightShown=FightBanner((centerFeedback?44:0)+(int)(eventH+questH));
                FloorComedy(room,fightShown,eventH+questH);
            }
            if(!playingOnline || (!local.Room.ExitHeld && local.Room.DepartureNotice.Length==0))
            {
                ToolCard(k,Right-270,H-Top-60);
            }
            if(k.HitAt>0 && state.Tick-k.HitAt<12)
            {
                int tier=state.Tick-hitTierTick<14?hitTier:1;
                double age=(state.Tick-k.HitAt)/12.0;
                double alpha=Math.Min(1.0,(1-age)*1.4);
                double inner=tier>=3?11:tier==2?10:8;
                double outer=(tier>=3?28:tier==2?23:17)+age*4;
                double thick=tier>=3?4.4:tier==2?3.6:2.6;
                int col=tier>=3?0xff3848:tier==2?Gold:White;
                for(int n=0;n<4;++n)
                {
                    At(Mid,H*.5,Math.PI*(.25+n*.5));
                    Stroke(inner,0,outer,0,thick+2.2,Deep,.82*alpha);
                    Stroke(inner,0,outer,0,thick,col,alpha);
                    Back();
                }
                if(tier>=2)
                    Arc(Mid,H*.5,outer+3,2.2,0,Math.PI*2,col,.55*alpha);
            }
            // Radial anime-style edge speed lines during Rush, Overclock or high-speed Cart Turbo!
            if(!options.ReducedMotion && player.RideTicks==0 &&
                (k.RushUntil>state.Tick || k.HasMod(ComboMod.Overclock) || (Driving && cart.Velocity.Length>4.4)))
            {
                double str=Driving && cart.Velocity.Length>4.4 ? Math.Min(1.0,(cart.Velocity.Length-4.2)/3.5) : .72;
                int lineCol=k.HasMod(ComboMod.Overclock)?0xff70e0:0x7df9ff;
                for(int i=0;i<12;++i)
                {
                    double a=i*(Math.PI*2/12.0)+((state.Tick/2)%3)*.06;
                    double cos=Math.Cos(a), sin=Math.Sin(a);
                    double r0=Math.Min(W,H)*(.42+((i*7+state.Tick)%5)*.02);
                    double r1=Math.Max(W,H)*.62;
                    Stroke(Mid+cos*r0,H*.5+sin*r0,Mid+cos*r1,H*.5+sin*r1,2.2,lineCol,.22*str);
                }
            }
            if(!busy && nearVending) VendingBar(k,room);
            else if(!busy) Advice(k,room);
        }

        // Compact combo mod micro-badges tucked cleanly beneath the unified Top-Left Mission Pill.
        private void ModStrip(StaffKit k)
        {
            if(k.Mods==ComboMod.None) return;
            double mx=Left, my=Top+58;
            ComboMod[] all={ComboMod.StunStapler,ComboMod.RicochetPan,ComboMod.RocketChair,ComboMod.JetCart,ComboMod.Overclock,ComboMod.MagnetCart};
            int[] hues={0x63f5ff,Gold,0xff8e42,0x59ffd1,0xff70b8,0x86f0ff};
            for(int i=0;i<all.Length;++i)
            {
                if(!k.HasMod(all[i])) continue;
                string tag=Loc.ModShort(all[i]);
                double mw=Math.Max(42,Width(tag,11)+14);
                Box(mx,my,mw,20,0x0c2c38,6,.90);
                Box(mx+3,my+1.5,mw-6,2,hues[i],1);
                Type(tag,mx+mw*.5,my+11,11,hues[i]);
                mx+=mw+4;
            }
        }

        // Sleek Style Rank & Coin Multiplier badge (D -> SSS · x2.00), only visible once StylePoints > 0.
        private void StyleRankBadge(StaffKit k)
        {
            if(k.StylePoints<=0) return;
            int grade=k.StyleGrade();
            string rank=StaffKit.StyleGradeName(grade);
            int accent=grade>=5?0xff5cf4:grade==4?Gold:grade==3?0xff9448:grade==2?0x63f5ff:grade==1?Green:Paper;
            double y=Top+(k.Mods!=ComboMod.None?84:58);
            double w=148, h=30;
            Glass(Left,y,w,h,Deep,9,.90,accent);
            Box(Left+6,y+5,34,20,accent,6);
            Type(rank,Left+23,y+15,14,Ink);
            Type("×"+k.StyleMultiplier().ToString("0.00"),Left+48,y+11,13,accent,0);
            Type(k.StylePoints+" SP",Left+w-8,y+11,11,Paper,1,bold:false);
            int prev=StaffKit.StylePrevThreshold(grade), next=StaffKit.StyleNextThreshold(grade);
            double frac=grade>=5?1.0:Math.Min(1.0,Math.Max(0,(k.StylePoints-prev)/(double)Math.Max(1,next-prev)));
            Box(Left+48,y+22,w-56,3.5,0x1d3b49,1.5);
            if(frac>0) Box(Left+48,y+22,(w-56)*frac,3.5,accent,1.5);
        }

        // Dramatic 1.3s comic letterbox Boss Entrance Splash for the 5 signature Campaign Bosses (non-blocking).
        private void BossIntroSplash(DepartmentState room)
        {
            if(fx.Showdown==null || player.RideTicks>0 || room.BossArchetype==BossKind.Classic) return;
            if(local!=null && (local.MapOpen || local.AlbumOpen || local.EmoteWheelOpen)) return;
            if(!room.Boss.Alive || room.Boss.Maximum<=0) return;
            if(state.RoundId!=introRoundId || player.Floor!=introFloor || room.BossArchetype!=introKind)
            {
                introRoundId=state.RoundId;
                introFloor=player.Floor;
                introKind=room.BossArchetype;
                introStartTick=state.Tick;
            }
            int age=state.Tick-introStartTick;
            const int duration=68;
            if(age<0 || age>=duration) return;
            double alpha=age<4?Math.Min(1.0,.86+age*.04):age>duration-16?(duration-age)/16.0:1.0;
            if(alpha<=.02) return;
            bool finale=room.BossArchetype==BossKind.CeoMech;
            int stripeCol=finale?0xe62626:0xd97706;
            // Subtle cinematic top/bottom accent bars
            Box(0,0,W,8,stripeCol,0,.78*alpha);
            Box(0,H-8,W,8,stripeCol,0,.78*alpha);
            double slide=!options.ReducedMotion && age<10 ? 32*Math.Pow(1-age/10.0,2) : 0;
            double bw=Math.Min(W-160,500), bh=52;
            // Lower-third cinema title bar (NEVER covers the Boss's 3D face or center crosshair!)
            double bx=Mid-bw*.5-slide, by=H-Top-126;
            Box(bx+4,by+5,bw,bh,0x040b14,12,.55*alpha);
            Glass(bx,by,bw,bh,finale?0x380c15:0x102233,12,.92*alpha,finale?Gold:stripeCol);
            Box(bx,by,7,bh,finale?Gold:stripeCol,3,alpha);
            string title="★ "+Loc.BossArchetypeName(room.BossArchetype);
            string sub;
            switch(room.BossArchetype)
            {
                case BossKind.SecurityChief:
                    sub=Loc.T("B2 GARAGE BOSS · RAM WITH TURBO FORKLIFT!","B2 物流仓 Boss · 启动暴走叉车破甲重击！");
                    break;
                case BossKind.HeadChef:
                    sub=Loc.T("03F CANTEEN BOSS · STUN OR SLIP FOR 2× CRIT!","03F 食堂 Boss · 咖啡滑倒/电击触发 2 倍暴击！");
                    break;
                case BossKind.StreamProducer:
                    sub=Loc.T("23F STUDIO BOSS · LURE ONTO PTO LEAVE FORM!","23F 直播间 Boss · 诱骗盖请假单短路反噬！");
                    break;
                case BossKind.KpiAuditor:
                    sub=Loc.T("28F ATRIUM BOSS · MICROWAVE & STAPLER BREAK!","28F 中庭 Boss · 微波炉与定身枪破防加伤！");
                    break;
                default:
                    sub=Loc.T("50F ROOFTOP FINALE · BREAK 996 SHIELD TO BOARD CHOPPER!","50F 天台终局决战 · 击碎 996 护盾召唤撤离直升机！");
                    break;
            }
            Type(title,Mid-slide,by+20,21,finale?Gold:White,alpha:alpha,limit:bw-36);
            Type(sub,Mid-slide,by+42,12.5,finale?0xffb8a0:0x93e2ff,bold:false,alpha:alpha,limit:bw-36);
        }

        // Non-intrusive Stage 1 First-Day Onboarding 4-Step Micro-Checklist (only on first Campaign run).
        private void FirstDayGuide(StaffKit k,DepartmentState room)
        {
            if(local==null || !local.InCampaign || local.Session.Shift==null ||
                local.Session.Shift.CampaignStage!=1 || local.Career==null ||
                local.Career.CampaignClearedMask!=0) return;
            if(local.MapOpen || local.AlbumOpen || local.EmoteWheelOpen ||
                Warning || nearVending || player.RideTicks>0 || Driving) return;
            // Hide checklist while Boss entrance splash is playing so opening frame breathes cleanly!
            if(state.RoundId==introRoundId && player.Floor==introFloor &&
                state.Tick-introStartTick>=0 && state.Tick-introStartTick<68) return;
            double y=Top+60;
            if(k.Mods!=ComboMod.None) y+=24;
            if(k.StylePoints>0) y+=34;
            bool stampVisible=local.StampIds!=0 && local.StampAt>=local.FloorSince &&
                state.Tick-local.StampAt>=0 && state.Tick-local.StampAt<134;
            if(stampVisible) y+=54;
            double x=Left, w=216, h=96;
            Glass(x,y,w,h,Deep,10,.82,0x38bdf8);
            Box(x+8,y+2,w-16,2,0x38bdf8,1,.85);
            Type(Loc.T("DAY 1 CHECKLIST","入职首日逃生指南"),x+12,y+13,11.5,0x7dd3fc,0,limit:w-24);
            bool[] done={
                local.OnboardGrabbed || state.Holders.ContainsKey(slot) || state.Delivered.Count>0,
                local.OnboardHitBoss || (room.Boss.Maximum>0 && room.Boss.Health<room.Boss.Maximum),
                local.OnboardBoughtMod || k.Mods!=ComboMod.None || k.WeaponTier>0 || k.Item!=Supply.None,
                local.OnboardBossDown || (room.Boss.Maximum>0 && !room.Boss.Alive)
            };
            string[] items={
                Loc.T("[LMB] Haul 1 Coworker","[左键] 拖起 1 名同事"),
                Loc.T("[RMB/G] Hit Floor Boss","[右键/G] 攻击 Boss"),
                Loc.T("[3-5] Buy Vending Mod","[3-5] 售货机买改装"),
                Loc.T("KO Boss → [E] Clock Out","放倒 Boss → 绿梯 [E]")
            };
            for(int i=0;i<4;++i)
            {
                double ry=y+31+i*17.5;
                bool ok=done[i];
                Box(x+10,ry-6,12,12,ok?Green:0x1b3a4a,3);
                if(ok) Type("✓",x+16,ry,9.5,Ink);
                else Type((i+1).ToString(),x+16,ry,9,0x7dd3fc);
                Type(items[i],x+28,ry,11.5,ok?Green:Paper,0,bold:ok,limit:w-34);
            }
        }

        private void ImpactFlash(StaffKit k,DepartmentState room)
        {
            if(options.ReducedMotion || state.Tick<=0 || player.RideTicks>0) return;
            double flash=0;
            int col=0xfff0a6;
            if(room.Boss.OutAt>0 && state.Tick-room.Boss.OutAt>=0 && state.Tick-room.Boss.OutAt<4)
            {
                flash=.26*(1-(state.Tick-room.Boss.OutAt)/4.0);
                col=Gold;
            }
            for(int i=0;i<fx.Showdown.PropCount;++i)
            {
                var pr=fx.Showdown.Prop(i);
                if(pr.Kind!=ChaosPropKind.BlastWave || pr.Floor!=player.Floor) continue;
                int age=state.Tick-pr.Born;
                if(age>=0 && age<4 && player.Position.DistanceTo(pr.Position)<14)
                {
                    flash=Math.Max(flash,.24*(1-age/4.0));
                    col=0xffd268;
                }
            }
            if(flash>.01)
            {
                Box(0,0,W,18,col,0,flash);
                Box(0,H-18,W,18,col,0,flash);
                Box(0,0,18,H,col,0,flash);
                Box(W-18,0,18,H,col,0,flash);
            }
        }

        private void FloatingPopups(StaffKit k,DepartmentState room)
        {
            if(fx.Showdown==null || player.RideTicks>0) return;
            if(state.RoundId!=popRoundId || state.Tick<popLastTick || player.Floor!=popLastFloor)
            {
                popRoundId=state.RoundId;
                popLastTick=state.Tick;
                popLastFloor=player.Floor;
                popLastCoins=k.Coins;
                Array.Clear(pops,0,pops.Length);
                for(int j=0;j<4;++j) popLastHp[j]=room.Actor(j).Health;
                popLastHp[4]=fx.Showdown.DirectorFloor==player.Floor?fx.Showdown.Director.Health:0;
            }
            else if(state.Tick>popLastTick)
            {
                for(int j=0;j<4;++j)
                {
                    var a=room.Actor(j);
                    int prev=popLastHp[j];
                    if(a.Health<prev && prev>0)
                    {
                        int dmg=prev-a.Health;
                        bool ko=!a.Alive;
                        bool weak=j==1 && dmg>=4 && room.BossArchetype!=BossKind.Classic;
                        string txt=ko
                            ? (j==1 && room.BossArchetype==BossKind.CeoMech?Loc.T("★ CEO MECH KO! +400c","★ 董事长机甲宕机！+400币"):
                               j==1?Loc.T("★ BOSS KO! KEYCARD!","★ BOSS 击倒！门禁解锁！"):Loc.T("KO!","击倒！"))
                            : (weak?Loc.T("WEAK POINT -","破防重创 -")+dmg+"!":dmg>=3?Loc.T("CRIT -","暴击 -")+dmg+"!":"-"+dmg+"!");
                        int popCol=ko?Gold:weak?0x63f5ff:dmg>=3?0xff4d3b:0xffe46b;
                        hitTier=ko?3:(dmg>=3||weak)?2:1;
                        hitTierTick=state.Tick;
                        PushPop(a.Position,j==1?2.65:1.95,player.Floor,txt,popCol,ko?65:weak?52:40,ko||dmg>=3);
                    }
                    popLastHp[j]=a.Health;
                }
                if(fx.Showdown.DirectorFloor==player.Floor)
                {
                    var d=fx.Showdown.Director;
                    int prev=popLastHp[4];
                    if(d.Health<prev && prev>0)
                    {
                        int dmg=prev-d.Health;
                        bool ko=!d.Alive;
                        PushPop(d.Position,2.55,player.Floor,ko?Loc.T("★ DIRECTOR KO! +200c","★ 总监击退！+200币"):"-"+dmg+"!",
                            ko?Gold:0xff3b8d,ko?65:40,ko||dmg>=3);
                    }
                    popLastHp[4]=d.Health;
                }
                for(int i=0;i<fx.Showdown.PropCount;++i)
                {
                    var pr=fx.Showdown.Prop(i);
                    if(pr.Kind==ChaosPropKind.BlastWave && pr.Floor==player.Floor && pr.Born>popLastTick && pr.Born<=state.Tick)
                        PushPop(pr.Position,1.65,player.Floor,Loc.T("BOOM!!","爆破！！"),0xff7c2e,46,true);
                }
                if(k.Coins>popLastCoins)
                {
                    int delta=k.Coins-popLastCoins;
                    if(delta>=15)
                        PushPop(player.Position+PlanPoint.Forward(player.Yaw)*2.6+PlanPoint.Right(player.Yaw)*.68,2.10,player.Floor,
                            "+"+delta+Loc.T("c","币"),Gold,42,delta>=80);
                }
                popLastCoins=k.Coins;
                popLastTick=state.Tick;
            }
            for(int i=0;i<pops.Length;++i)
            {
                var p=pops[i];
                if(string.IsNullOrEmpty(p.Text) || p.Floor!=player.Floor) continue;
                int age=state.Tick-p.Born;
                if(age<0 || age>=p.Duration) continue;
                double f=age/(double)p.Duration;
                double alpha=f<.7?1.0:Math.Max(0,(1.0-f)/.3);
                double lift=options.ReducedMotion?.25:f*1.15;
                System.Drawing.PointF pt;
                if(!G.Camera.Project(V3.At(p.At,p.Height+lift),G.Width,G.Height,out pt)) continue;
                double ux=pt.X/Scale, uy=pt.Y/Scale;
                if(ux<Left || ux>Right || uy<Top+36 || uy>H-Top-36) continue;
                double sz=p.Big?20:16;
                double bw=Math.Max(52,Width(p.Text,sz)+20);
                Box(ux-bw*.5,uy-sz*.65,bw,sz*1.32,0x08131d,8,.82*alpha);
                Type(p.Text,ux,uy,sz,p.Color,alpha:alpha);
            }
        }

        private void HotPotatoAndVipBadges()
        {
            if(fx.Showdown==null || fx.Showdown.CampaignStage<=0 || ridersInView==null || player.RideTicks>0) return;
            for(int i=0;i<Math.Min(2,ridersInView.Length);++i)
            {
                var r=ridersInView[i];
                if(!r.Active || r.Floor!=player.Floor) continue;
                double dist=player.Position.DistanceTo(r.Position);
                if(dist<1.6 || dist>14.0) continue;
                System.Drawing.PointF pt;
                if(!G.Camera.Project(V3.At(r.Position,2.24),G.Width,G.Height,out pt)) continue;
                double ux=pt.X/Scale, uy=pt.Y/Scale;
                if(ux<Left+175 || ux>Right-175 || uy<Top+84 || uy>H-Top-96) continue;
                bool potato=i==0;
                int bg=potato?0x4c1018:0x362408;
                int acc=potato?0xff5436:Gold;
                string txt=potato
                    ?Loc.T("! HOT POTATO +150c · TOSS [C]","! 烫手山芋 +150币 · 按 [C] 传球")
                    :Loc.T("★ VIP +200c JACKPOT!","★ 金猪巨佬 +200 币大奖！");
                double bw=Math.Max(128,Width(txt,12)+18);
                Glass(ux-bw*.5,uy-13,bw,24,bg,8,.90,acc);
                Type(txt,ux,uy-1,12,acc);
            }
        }

        private void ExitBetrayalWarning()
        {
            if(peersInView==null || state.Connected.Count<2 || (state.VoteRemaining<=0 && state.HoldTicks<=0)) return;
            int outside=ExitBetrayal.CountOutside(state,peersInView);
            if(outside<=0) return;
            bool meInside=ExitBetrayal.InGreenExit(player);
            double bw=Math.Min(W-2*Left-120,560);
            double by=Top+124;
            double pulse=options.ReducedMotion?.92:.78+.18*Math.Sin(state.Tick*.36);
            int bg=meInside?0x4a240c:0x5e1018;
            int acc=meInside?Gold:0xff5a4a;
            string sec=state.VoteRemaining>0?((state.VoteRemaining+49)/50).ToString()+"s":Loc.T("NOW","立刻");
            string msg=meInside
                ?Loc.T("😈 "+outside+" CREWMATE(S) OUTSIDE! Departing now slams the door on them ("+sec+")",
                    "😈 还有 "+outside+" 名队友在绿梯门外！现在发车 = 关门卖队友！（"+sec+"）")
                :Loc.T("⚠ EXIT DOORS CLOSING ("+sec+")! RUSH FLOOR 1 GREEN LIFT OR GET LEFT BEHIND!",
                    "⚠ 队友正在发车（"+sec+"）！快冲 1 层绿梯不然被关门外留守 996！");
            Glass(Mid-bw*.5,by,bw,36,bg,11,pulse,acc);
            Type(msg,Mid,by+18,14,acc,limit:bw-20);
        }

        private void BurnoutOverlays(StaffKit k)
        {
            if(fx.Showdown==null || player.RideTicks>0) return;
            if(k.Downed(state.Tick))
            {
                int sec=Math.Max(1,(k.SlowUntil-state.Tick+49)/50);
                double bw=Math.Min(W-2*Left-180,470);
                double by=H-Top-122;
                double pulse=options.ReducedMotion?.90:.76+.20*Math.Sin(state.Tick*.28);
                Glass(Mid-bw*.5,by,bw,38,0x4a1018,11,pulse,0xff4d3b);
                string txt=Loc.T("☕ 996 BURNOUT! Crawl to ally for [E] Coffee Revive ("+sec+"s)",
                    "☕ 996 过劳晕倒！爬向队友按 [E] 或射击泼咖啡救起 ("+sec+"秒)");
                Type(txt,Mid,by+19,15,Gold,limit:bw-20);
            }
            int ramLoadedSlot=-1, nearbyDownedSlot=-1;
            foreach(int other in state.Connected)
            {
                if(other==slot) continue;
                var ok=fx.Showdown.Kit(other);
                if(!ok.Downed(state.Tick)) continue;
                var p=Peer(other);
                if(p.Floor!=player.Floor || p.RideTicks>0) continue;
                bool onCart=LocalCart && p.Position.DistanceTo(cart.Position)<=0.95;
                if(onCart) ramLoadedSlot=other;
                else if(nearbyDownedSlot<0) nearbyDownedSlot=other;
                System.Drawing.PointF pt;
                if(!G.Camera.Project(V3.At(p.Position,onCart?1.85:1.45),G.Width,G.Height,out pt)) continue;
                double ux=pt.X/Scale, uy=pt.Y/Scale;
                if(ux<Left || ux>Right || uy<Top || uy>H-Top) continue;
                string tag=onCart
                    ?Loc.T("🛒 HUMAN RAM P"+(other+1)+"! [SPACE] BOWL!","🛒 人肉战车 P"+(other+1)+"！[空格] 发射！")
                    :Loc.T("☕ REVIVE [E] OR SCOOP WITH CART!","☕ [E] 泼咖啡救起 · 或推车撞上装车！");
                double w=Math.Max(148,Width(tag,14)+24);
                Glass(ux-w*.5,uy-30,w,30,onCart?0x4a2408:0x4a1018,10,.95,Gold);
                Type(tag,ux,uy-15,14,Gold);
            }
            if(Driving && !k.Downed(state.Tick) && (ramLoadedSlot>=0 || nearbyDownedSlot>=0))
            {
                double bw=Math.Min(W-2*Left-140,560);
                double by=H-Top-122;
                string msg=ramLoadedSlot>=0
                    ?Loc.T("🛒 HUMAN RAM LOADED (P"+(ramLoadedSlot+1)+")! Ram Boss · [Space/C] Bowl · Green Lift Revives!",
                        "🛒 人肉战车已装填（P"+(ramLoadedSlot+1)+"）！撞晕 Boss · [空格/C] 发射保龄球 · 进绿梯自动复活！")
                    :Loc.T("🛒 Downed P"+(nearbyDownedSlot+1)+" ahead — ram with Cart to scoop them onto the flatbed!",
                        "🛒 队友 P"+(nearbyDownedSlot+1)+" 过劳倒地 — 开推车撞上直接装车当人肉战车！");
                Glass(Mid-bw*.5,by,bw,36,ramLoadedSlot>=0?0x4c2408:0x173b40,11,.94,Gold);
                Type(msg,Mid,by+18,14,Gold,limit:bw-20);
            }
        }

        private void ChaosStatusOverlay(StaffKit k)
        {
            if(k.Tumbling(state.Tick))
            {
                double a=options.ReducedMotion?.08:.12+.06*Math.Sin(state.Tick*.55);
                Box(0,0,W,16,0xff5a2c,0,a);
                Box(0,H-16,W,16,0xff5a2c,0,a);
                Box(0,0,16,H,0xff5a2c,0,a);
                Box(W-16,0,16,H,0xff5a2c,0,a);
            }
            else if(k.Slipping(state.Tick))
            {
                double a=options.ReducedMotion?.07:.10+.05*Math.Sin(state.Tick*.45);
                Box(0,H-14,W,14,0xffc94a,0,a);
                Box(0,0,12,H,0xffc94a,0,a*.7);
                Box(W-12,0,12,H,0xffc94a,0,a*.7);
            }
        }

        private void ProximityVoiceOverlays()
        {
            if(local==null || local.Room==null) return;
            // 1. Live 3D sound-wave badge above speaking teammates' heads!
            int mask=local.Mixer.SpeakingMask;
            if(mask!=0 && peersInView!=null)
            {
                foreach(int other in state.Connected)
                {
                    if(other==slot || (mask&(1<<other))==0) continue;
                    var p=Peer(other);
                    if(p.Floor!=player.Floor || p.RideTicks>0) continue;
                    System.Drawing.PointF pt;
                    if(!G.Camera.Project(V3.At(p.Position,2.52),G.Width,G.Height,out pt)) continue;
                    double ux=pt.X/Scale, uy=pt.Y/Scale;
                    if(ux<Left || ux>Right || uy<Top || uy>H-Top) continue;
                    double lvl=local.Mixer.VoiceLevel(other);
                    bool muffled=fx.Showdown!=null && other<fx.Showdown.Count && fx.Showdown.Kit(other).Downed(state.Tick);
                    int acc=muffled?Gold:Green;
                    string who=local.CrewDisplayName(other);
                    string tag=muffled?Loc.T(who+" (Muffled)",who+"（虚弱变糊）")
                        :Loc.T(who+" Voice",who+" 语音中");
                    double bw=Math.Max(82,Width(tag,13)+32);
                    Glass(ux-bw*.5,uy-26,bw,24,Deep,9,.90,acc);
                    // Mini live equalizer bars
                    for(int b=0;b<3;++b)
                    {
                        double h=4+Math.Min(12,lvl*16*(0.55+0.45*Math.Abs(Math.Sin(state.Tick*.35+b*1.4))));
                        Box(ux-bw*.5+8+b*4,uy-14-h*.5,2.5,h,acc,1);
                    }
                    Type(tag,ux+9,uy-14,12,acc);
                }
            }
            // 2. Compact Mic / PTT status pill cleanly docked ABOVE the bottom-left Floor card (zero overlap!)
            bool voiceOn=local.Client.ProximityVoice;
            bool talk=local.MicTransmitting || (voiceOn && local.PttHeld);
            double px=Left, py=H-Top-94;
            string micLabel=!voiceOn?Loc.T("MIC OFF · [M]","近场麦关闭 · [M]")
                :talk?Loc.T("TALKING · 3D PROXIMITY","3D 近场通话中...")
                :local.Client.VoiceOpenMic?Loc.T("OPEN MIC · [M]","自由麦待命 · [M]")
                :Loc.T("PTT [Z] · [M] Mode","按住 [Z] 说话 · [M]");
            double mw=Math.Max(156,Width(micLabel,12)+36);
            int bg=talk?0x0d4a3a:voiceOn?Deep:0x361c22;
            int fg=talk?Green:voiceOn?0xc7e6e2:0xfca5a5;
            int led=talk?Green:voiceOn?Gold:0xff5a4a;
            Glass(px,py,mw,26,bg,9,.90,talk?Green:voiceOn?0x3a6e6c:0x9e3529);
            Disk(px+14,py+13,4.5,led);
            Type(micLabel,px+24,py+13,12,fg,0,limit:mw-32);
        }

        private void EmoteBubbles()
        {
            if(fx.Showdown==null) return;
            foreach(int other in state.Connected)
            {
                var ok=fx.Showdown.Kit(other);
                if(!ok.EmoteActive(state.Tick)) continue;
                var p=Peer(other);
                if(p.Floor!=player.Floor || p.RideTicks>0) continue;
                string txt=Loc.EmoteText(ok.Emote);
                int accent=ok.Emote==EmoteKind.Help||ok.Emote==EmoteKind.Boss?Coral:
                    ok.Emote==EmoteKind.Catch||ok.Emote==EmoteKind.Nice?Gold:
                    ok.Emote==EmoteKind.Sorry?Lilac:Green;
                if(other==slot)
                {
                    double bw=Math.Max(104,Width(txt,15)+28);
                    Glass(Mid-bw*.5,Top+96,bw,30,Deep,11,.92,accent);
                    Type(txt,Mid,Top+111,15,accent);
                    continue;
                }
                System.Drawing.PointF pt;
                if(!G.Camera.Project(V3.At(p.Position,2.28),G.Width,G.Height,out pt)) continue;
                double ux=pt.X/Scale, uy=pt.Y/Scale;
                if(ux<Left || ux>Right || uy<Top || uy>H-Top) continue;
                double w=Math.Max(82,Width(txt,14)+22);
                Glass(ux-w*.5,uy-28,w,28,Deep,10,.94,accent);
                Type(txt,ux,uy-14,14,accent);
            }
        }

        private void DrawEmoteWheel()
        {
            EmoteKind[] list={EmoteKind.Help,EmoteKind.Catch,EmoteKind.Boss,EmoteKind.Sorry,EmoteKind.GoLift,EmoteKind.Nice};
            int[] cols={Coral,Gold,0xff4d6d,Lilac,Green,0x63f5ff};
            double cx=Mid, cy=H*.48, rad=104;
            Disk(cx,cy,42,Deep,.92);
            Type(Loc.T("PING","快捷呼喊"),cx,cy-6,13,Gold);
            Type(Loc.T("1-6 / V","按 1-6 或 V"),cx,cy+11,10,Paper,bold:false);
            for(int i=0;i<6;++i)
            {
                double ang=-Math.PI*.5+i*Math.PI/3.0;
                double bx=cx+Math.Cos(ang)*rad, by=cy+Math.Sin(ang)*rad;
                Glass(bx-56,by-19,112,38,Deep,11,.94,cols[i]);
                Key((i+1).ToString(),bx-40,by,20,18,cols[i],Ink);
                Type(Loc.EmoteText(list[i]),bx+10,by,13,White,limit:74);
            }
        }

        // Clean single-focus Roguelite Vending Shop bar at bottom-center with [6] Reroll.
        private void VendingBar(StaffKit k,DepartmentState room)
        {
            double baseY=H-Top-62;
            vendingDrawn=true;
            vendingTopY=baseY-30;
            double slotW=172, gap=10, totalW=slotW*3+gap*2;
            double x0=Mid-totalW*.5;
            Glass(x0,baseY-30,totalW,25,0x0b3240,9,.94,Gold);
            string header=Loc.T("VENDING · "+k.Coins+"c","售货机 · "+k.Coins+" 币");
            Type(header,x0+12,baseY-17.5,13,Gold,0,limit:175);
            bool canReroll=k.Coins>=ShowdownTuning.CostReroll;
            Key("6",x0+totalW-262,baseY-17.5,18,16,canReroll?0x63f5ff:0x4a636b,canReroll?Ink:Paper);
            Type(Loc.T("Reroll 20c","刷新 20币"),x0+totalW-248,baseY-17.5,11.5,canReroll?0x63f5ff:0x7d9298,0,bold:false,limit:95);
            bool canGacha=k.Coins>=50;
            Box(x0+totalW-148,baseY-27,144,19,canGacha?0x4f1545:0x1b2e38,6,.95);
            Key("7",x0+totalW-135,baseY-17.5,18,16,canGacha?0xff70e0:0x4a636b,canGacha?Ink:Paper);
            Type(Loc.T("Gacha 50c!","黑心盲盒 50币"),x0+totalW-121,baseY-17.5,11.5,canGacha?Gold:0x7d9298,0,limit:114);
            string[] keys={"3","4","5"};
            int[] accents={0x63f5ff,0xffa042,Green};
            for(int i=0;i<3;++i)
            {
                var offer=room.Offer(i);
                int price=ShowdownPlay.OfferPrice(offer);
                string title=Loc.ShopOfferName(offer);
                int accent=offer==ShopOffer.Microwave?Coral:offer==ShopOffer.CoffeeSpill?Gold:
                    offer==ShopOffer.Grapple?0x5ef8ff:offer==ShopOffer.Overclock?0xff70b8:accents[i];
                double sx=x0+i*(slotW+gap);
                bool afford=k.Coins>=price;
                double alpha=afford?.94:.58;
                Glass(sx,baseY,slotW,50,afford?0x0f3242:Deep,11,alpha,afford?accent:0);
                Key(keys[i],sx+22,baseY+25,25,22,afford?accent:0x5a7278,afford?Ink:Paper);
                Type(title,sx+40,baseY+17,14,afford?White:0x8fa4aa,0,limit:slotW-46);
                string sub=afford
                    ?Loc.T(price+" coins · ["+keys[i]+"]",price+" 币 · 按 "+keys[i])
                    :Loc.T("Need "+price,price+" 币不足");
                Type(sub,sx+40,baseY+35,12,afford?Gold:0x7d9298,0,bold:false,limit:slotW-46);
            }
        }

        // Sleek horizontal 3-slot party-game hotbar (Weapon / Gear / Tool), symmetric 58px height to Bottom-Left Floor Badge.
        private void ToolCard(StaffKit k,double x,double y)
        {
            const double slotW=86, gap=6, h=58;
            int weaponHue=k.Weapon==Weapon.Stapler?Blue:k.Weapon==Weapon.Cannon?Coral:
                k.Weapon==Weapon.Shredder?Lilac:k.Weapon==Weapon.Pan?Gold:White;
            bool wear=k.Wear!=Workwear.None;
            bool tool=k.Item!=Supply.None;

            // Slot 1: Weapon [1] / [RMB]
            Glass(x,y,slotW,h,Deep,11,.90,weaponHue);
            Key("1",x+14,y+15,18,16,weaponHue,Ink);
            Type(Driving?"—":hand!=null?Loc.T("SLIDE","滑椅"):Loc.T("RMB","右键"),
                x+slotW-8,y+15,11,Driving?0x6f8b92:hand!=null?Gold:Paper,1,bold:false);
            Type(Loc.WeaponShort(k.Weapon)+(k.WeaponTier>0?" +"+k.WeaponTier:""),x+slotW*.5,y+38,14,weaponHue,limit:slotW-10);
            if(k.ReadyAt>state.Tick)
            {
                double frac=(k.ReadyAt-state.Tick)/Math.Max(1.0,k.ReadyAt-k.FiredAt);
                Box(x+8,y+h-6,(slotW-16)*frac,3,weaponHue,1.5);
            }

            // Slot 2: Workwear [2]
            double x2=x+slotW+gap;
            Glass(x2,y,slotW,h,Deep,11,wear?.90:.68,wear?Lilac:0);
            Key("2",x2+14,y+15,18,16,wear?Lilac:0x4e6770,wear?Ink:Paper);
            if(k.Wear==Workwear.Badge)
            {
                string shieldTxt=k.ArmorReady>state.Tick?((k.ArmorReady-state.Tick+49)/50)+"s":Loc.T("RDY","可挡");
                Type(shieldTxt,x2+slotW-8,y+15,11,k.ArmorReady>state.Tick?Paper:Green,1);
            }
            Type(wear?Loc.WearShort(k.Wear):Loc.T("Gear","装备"),x2+slotW*.5,y+38,14,wear?Lilac:0x6d8990,limit:slotW-10);

            // Slot 3: Supply Tool [G] Use / [T] Drop-Share
            double x3=x2+slotW+gap;
            Glass(x3,y,slotW,h,Deep,11,tool?.90:.68,tool?Gold:0);
            Key("G",x3+14,y+15,18,16,tool?Gold:0x4e6770,tool?Ink:Paper);
            if(tool) Type(Loc.T("[T] DROP","[T] 共享"),x3+slotW-6,y+15,10,Green,1,limit:54);
            Type(tool?Loc.ToolShort(k.Item):Loc.T("Tool","道具"),x3+slotW*.5,y+38,14,tool?Gold:0x6d8990,limit:slotW-10);
        }

        private void Advice(StaffKit k,DepartmentState room)
        {
            if(bottomToastDrawn) return;
            int age=state.Tick-k.StoryAt;
            var map=fx.Tower.Map(player.Floor);
            var at=map.Annex;
            int visited=local==null?0:local.FloorSince;
            bool news=k.StoryAt>0 && k.StoryAt>=visited && age>=0 && age<(k.Story==Bulletin.Interrupt?40:k.Story==Bulletin.Archive||k.Story==Bulletin.Jackpot?160:92);
            string message=news?UpdateLine(k):"";
            int accent=Green;
            bool guide=false;
            if(k.Hurt(state.Tick))
            {
                int sec=(k.SlowUntil-state.Tick+49)/50;
                message=(k.Story==Bulletin.Reported?Loc.T("SNITCHED · ","被告密 · "):Loc.T("SLOWED · ","加班减速 · "))+
                    sec+"s"+(state.Connected.Count>1?Loc.T(" (Ally can shoot to cure)","（队友射击可解）"):"");
                accent=Coral;
            }
            else if(k.Recovering(state.Tick) && (message.Length==0 || k.Story==Bulletin.Hit || k.Story==Bulletin.Reported))
            {
                message=Loc.T("Slow cleared! Brief immunity","挣脱减速！短暂免疫");
                accent=Green;
            }
            else if(message.Length==0)
            {
                if(room.Prize(state.Tick) && !k.Has(StampBook.Boss) && state.Tick-room.Boss.OutAt<370)
                {
                    guide=true;
                    message=Loc.T("Golden Pan  ","黄金甩锅  ")+(int)Math.Ceiling(player.Position.DistanceTo(room.Boss.Position))+"m";
                    accent=Gold;
                }
                else if(k.GuardUntil>state.Tick || k.RushUntil>state.Tick)
                {
                    bool shield=k.GuardUntil>state.Tick;
                    int remain=(shield?k.GuardUntil:k.RushUntil)-state.Tick;
                    message=(shield?Loc.T("SHIELD ","反弹护盾 "):Loc.T("BOOST ","加速中 "))+((remain+49)/50)+"s";
                    accent=shield?Blue:Green;
                }
                else if(hand==null && room.Ready(state.Tick) &&
                    player.Position.DistanceTo(at.Feature(state.Tick))<3.6)
                {
                    message=Loc.FeatureHint(map.Number);
                    accent=Paper;
                }
                else if((room.WeaponMask&(1<<slot))==0 && state.Tick-visited<165 && hand==null)
                {
                    guide=true;
                    message=Loc.T("Weapon nearby  ","靠近捡武器  ")+(int)Math.Ceiling(player.Position.DistanceTo(at.Armory))+"m";
                    accent=Blue;
                }
                else if(!room.Found && player.Position.Y>22 && Math.Abs(player.Position.X-at.HiddenDoor.X)<10)
                {
                    message=Loc.T("Suspicious cabinet near yellow stripes...","黄黑地标旁的文件柜有点可疑……");
                    accent=Gold;
                }
            }
            if(GuideToLeave(k,room,map,ref message,ref accent)) guide=false;
            if(message.Length==0) return;
            bottomToastDrawn=true;
            double width=Math.Min(W-2*Left-480,Width(message,15)+(guide?56:32));
            if(width<160) width=Math.Min(W-2*Left-300,Width(message,15)+(guide?56:32));
            double y=bottomPrimaryDrawn?H-Top-92:H-Top-48;
            Glass(Mid-width*.5,y-15,width,30,Deep,10,.86);
            if(guide) Arrow(Mid-width*.5+18,y,PlayHints.Direction(player,accent==Gold?room.Boss.Position:at.Armory),.72,accent);
            Type(message,Mid+(guide?10:0),y,15,accent,limit:width-(guide?38:18));
        }

        private void BigEventOverlay()
        {
            if(fx.Showdown==null || !fx.Showdown.EventActive(state.Tick)) return;
            var ev=fx.Showdown.BigEvent;
            double pulse=options.ReducedMotion?.62:.48+.34*Math.Sin(state.Tick*.14);
            if(ev==BigEventKind.TeamBuilding)
            {
                double a=.07+.04*pulse;
                Box(0,0,W,12,0xffd452,0,a);
                Box(0,H-12,W,12,0xffd452,0,a);
                for(int i=0;i<10;++i)
                {
                    double cx=(i<5?Left+20+i*36:Right-20-(i-5)*36);
                    double cy=Top+74+((i*37+(options.ReducedMotion?0:state.Tick*2))%68);
                    int col=i%3==0?Gold:i%3==1?Green:0xff82b0;
                    Disk(cx,cy,3.2,col,.42);
                }
            }
            else if(ev==BigEventKind.FireDrill)
            {
                double a=.10*pulse;
                Box(0,0,18,H,0xff472d,0,a);
                Box(W-18,0,18,H,0xff472d,0,a);
                Box(0,0,W,10,0xffa638,0,a*.85);
            }
            else if(ev==BigEventKind.YearEndAudit)
            {
                double a=.12;
                Box(0,0,20,H,0x3c1b6e,0,a);
                Box(W-20,0,20,H,0x3c1b6e,0,a);
                Box(0,0,W,10,0xff2e76,0,a*.65);
                Box(0,H-10,W,10,0x3c1b6e,0,a);
            }
            else if(ev==BigEventKind.Blackout)
            {
                // Moody dark office blackout vignette framing a glowing center flashlight beam!
                double dim=.68;
                double bw=W*.26, bh=H*.23;
                Box(0,0,W,bh,0x02060c,0,dim);
                Box(0,H-bh,W,bh,0x02060c,0,dim);
                Box(0,bh,bw,H-bh*2,0x02060c,0,dim);
                Box(W-bw,bh,bw,H-bh*2,0x02060c,0,dim);
                Box(bw,bh,W-bw*2,H-bh*2,0x050d1a,0,.18);
                Disk(Mid,H*.5,190,0xffe8a6,.07);
            }
            else if(ev==BigEventKind.SprinklerFlood)
            {
                double a=.11+.04*pulse;
                Box(0,0,W,14,0x4de6ff,0,a);
                Box(0,H-14,W,14,0x4de6ff,0,a);
                Box(0,0,14,H,0x4de6ff,0,a*.8);
                Box(W-14,0,14,H,0x4de6ff,0,a*.8);
                if(!options.ReducedMotion)
                {
                    for(int i=0;i<14;++i)
                    {
                        double dx=(i*97+(state.Tick*5))%(int)W;
                        double dy=(i*67+(state.Tick*13))%(int)H;
                        Stroke(dx,dy,dx-5,dy+22,1.6,0x9ef6ff,.35);
                    }
                }
            }
            else if(ev==BigEventKind.DeliveryStorm)
            {
                double a=.09+.04*pulse;
                Box(0,0,W,12,0xffc94a,0,a);
                Box(0,H-12,W,12,0x58ffd2,0,a);
            }
        }

        // Subtle crimson-amber top/bottom LED strips during the final 30s (17:59:30 -> 18:00 Overtime Lockdown).
        private void OvertimeLockdownOverlay()
        {
            bool explore=local!=null && local.FreeExplore;
            if(explore || state.Remaining>30*Round.TicksPerSecond || state.Finished) return;
            if(local!=null && (local.MapOpen || local.AlbumOpen)) return;
            if(fx.Showdown!=null && fx.Showdown.EventActive(state.Tick)) return;
            double pulse=options.ReducedMotion?.55:.45+.45*Math.Sin(state.Tick*.24);
            double a=.07+.08*pulse;
            Box(0,0,W,9,0xff4538,0,a);
            Box(0,H-9,W,9,0xff4538,0,a);
        }

        // Sleek WorkChat / DingTalk corporate IM overtime toast tucked cleanly in Top-Right below the clock.
        private void CorporateImToast(bool practice)
        {
            if(local==null || local.MapOpen || local.AlbumOpen || local.EmoteWheelOpen) return;
            if(player.RideTicks>0 || Driving || Warning || nearVending || gearDrawn || W<960) return;
            var ping=CorporateChat.Evaluate(state,fx,player.Floor,local.FreeExplore);
            if(!ping.Active) return;
            bool inCampaign=local.InCampaign && local.Session.Shift!=null;
            double y=Top+62+(inCampaign ? 54 : practice ? 36 : 0);
            double w=278, h=54;
            double fade=1.0;
            if(ping.Age<10) fade=ping.Age/10.0;
            else if(ping.Duration-ping.Age<18) fade=Math.Max(0,(ping.Duration-ping.Age)/18.0);
            if(fade<=.04) return;
            double slide=!options.ReducedMotion && ping.Age<12 ? 22*Math.Pow(1-ping.Age/12.0,2) : 0;
            double x=Right-w+slide;
            int bg=ping.Urgent ? 0x3b1522 : 0x09202d;
            Glass(x,y,w,h,bg,11,.92*fade,ping.Accent);
            Box(x+5,y+7,3.5,h-14,ping.Accent,2,fade);
            // Sender avatar circle + oppressive DingTalk/Feishu red 99+ unread badge
            Disk(x+25,y+27,13,ping.Accent,.94*fade);
            Type(ping.Initial,x+25,y+27,11,Ink,alpha:fade,limit:22);
            Box(x+29,y+10,18,12,0xe62626,6,fade);
            Type(ping.Urgent?"99+":"1",x+38,y+16,8.5,White,alpha:fade,limit:16);
            // Sender + CorpDing/飞钉 tag + live timestamp
            int senderColor=ping.Urgent?Gold:OfficeMesh.Mix(ping.Accent,White,.35);
            Type(ping.Sender,x+50,y+16,12,senderColor,0,alpha:fade,limit:142);
            Type(Loc.WorkChatApp()+" · "+ping.Clock,x+w-10,y+16,10,Paper,1,bold:false,alpha:.85*fade,limit:88);
            // Message preview line
            Type(ping.Body,x+50,y+37,13,White,0,bold:false,alpha:fade,limit:w-60);
        }

        // Ultra-slim single-line Big Event ribbon (replaces bloated 2-line top box).
        private double BigEventBanner(double extraOffset)
        {
            if(fx.Showdown==null || !fx.Showdown.EventActive(state.Tick)) return 0;
            var ev=fx.Showdown.BigEvent;
            int remain=(fx.Showdown.EventUntil-state.Tick+49)/50;
            string title=Loc.BigEventTitle(ev)+"  ·  "+Loc.BigEventShortHint(ev);
            int bg=ev==BigEventKind.TeamBuilding?0x36280c:ev==BigEventKind.FireDrill?0x4f1816:
                ev==BigEventKind.Blackout?0x091322:ev==BigEventKind.SprinklerFlood?0x0d3647:
                ev==BigEventKind.DeliveryStorm?0x2d2410:0x211142;
            int accent=ev==BigEventKind.TeamBuilding?Gold:ev==BigEventKind.FireDrill?0xff793b:
                ev==BigEventKind.Blackout?0xffe878:ev==BigEventKind.SprinklerFlood?0x68f4ff:
                ev==BigEventKind.DeliveryStorm?0x58ffd2:0xff408c;
            double width=Math.Min(W-2*Left-480,388);
            double x=Mid-width*.5;
            double y=Top+(Warning?(fx.IncidentFloor==player.Floor?74:44):0)+extraOffset;
            double slide=!options.ReducedMotion && state.Tick-fx.Showdown.EventAt<14?
                -14*Math.Pow(1-(state.Tick-fx.Showdown.EventAt)/14.0,2):0;
            Glass(x,y+slide,width,30,bg,10,.92,accent);
            Type(title,x+14,y+slide+15,13,accent,0,limit:width-66);
            Type(remain+"s",x+width-12,y+slide+15,14,White,1);
            return 36;
        }

        // Fixed-stage Campaign Quest & Stage 5 Evac Chopper Objective ribbon (works solo & co-op).
        private double CampaignQuestBanner(DepartmentState room,int offset,bool eventActive)
        {
            if(eventActive || centerFeedback || player.RideTicks>0 || room.BossArchetype==BossKind.Classic) return 0;
            bool downed=!room.Boss.Alive && room.Boss.Maximum>0;
            bool finale=room.BossArchetype==BossKind.CeoMech;
            // Declutter top-center viewport: show Boss weak-point tip during opening 9s or while Boss is undamaged,
            // and always show the green Evac objective once the Boss is down!
            int sinceFloor=local==null?state.Tick:state.Tick-local.FloorSince;
            if(!downed && sinceFloor>450 && room.Boss.Health<room.Boss.Maximum) return 0;
            string text;
            int bg, accent;
            if(downed)
            {
                bg=0x0d3629;
                accent=finale?Gold:Green;
                text=finale
                    ? Loc.T("★ EVAC CHOPPER CLEARED! BOARD GREEN LIFT TO ESCAPE 996!","★ 董事长机甲宕机！撤离直升机就位，全员冲绿梯逃离大厂！")
                    : Loc.T("✓ BOSS DOWN · KEYCARD UNLOCKED — HAUL CREW TO GREEN LIFT!","✓ 专属 Boss 已放倒 · 门禁卡到手 — 火速捞同事冲绿梯！");
            }
            else
            {
                bg=finale?0x46121b:0x142838;
                accent=finale?0xff5c38:Gold;
                switch(room.BossArchetype)
                {
                    case BossKind.SecurityChief:
                        text=Loc.T("WEAK POINT: Trigger Turbo Forklift to ram Security Chief (-5 HP)!","弱点机制：启动 B2 暴走叉车猛撞保安队长（-5 血重伤）→ 抢门禁卡！");
                        break;
                    case BossKind.HeadChef:
                        text=Loc.T("WEAK POINT: Stun / slip Head Chef for 2x CRIT damage!","弱点机制：咖啡渍滑倒或电击食堂大厨后，攻击造成 2 倍破防暴击！");
                        break;
                    case BossKind.StreamProducer:
                        text=Loc.T("WEAK POINT: Lure Boss onto Leave Form to zap Stream Producer (-4 HP)!","弱点机制：诱骗 Boss 踩请假单盖章，直接短路制片人（-4 血+长眩晕）！");
                        break;
                    case BossKind.KpiAuditor:
                        text=Loc.T("WEAK POINT: Microwave / Stun Stapler / Abyss deals +2 Audit Break!","弱点机制：微波炉 / 定身订书机 / 推下深渊对审计官造成 +2 破防伤害！");
                        break;
                    default:
                        text=Loc.T("50F FINALE: Crack CEO Mech's 996 Shield with Microwave / Rotor Wind / Pan!","50F 终局：用微波炉 / 停机坪强风 / 黄金锅击碎董事长机甲 996 护盾！");
                        break;
                }
            }
            double width=Math.Min(W-2*Left-440,426);
            double x=Mid-width*.5;
            double y=Top+(Warning?(fx.IncidentFloor==player.Floor?74:44):0)+offset;
            Glass(x,y,width,26,bg,9,.92,accent);
            Type(text,Mid,y+13,12.5,accent,limit:width-20);
            return 32;
        }

        private bool DirectorBanner(int offset)
        {
            var dir=fx.Showdown.Director;
            if(fx.Showdown.DirectorFloor!=player.Floor || !dir.Alive || dir.Maximum<=0) return false;
            bool ready=dir.Attack!=Strike.Waiting;
            int tone=RivalCostume.Accent[(int)Role.Director];
            bool hit=dir.HitAt!=0 && state.Tick-dir.HitAt<8;
            string tip=dir.Stunned>state.Tick?Loc.T("STUNNED!","定身中！"):
                dir.Attack==Strike.Laser?Loc.T("3x LASER!","三联激光！"):
                dir.Attack==Strike.Audit?Loc.T("SHOCKWAVE!","审计冲击波！"):
                Loc.T("BOSS · +200 COINS","打跑爆 200 币");
            double width=Math.Min(W-2*Left-480,388);
            double x=Mid-width*.5,y=Top+(Warning?(fx.IncidentFloor==player.Floor?74:44):0)+offset;
            Glass(x,y,width,48,ready?0x521030:0x13243e,12,.94,Gold);
            Disk(x+24,y+24,14,ready?tone:0x274166);
            Arrow(x+24,y+24,PlayHints.Direction(player,dir.Position),.88,ready?Deep:Gold);
            Type("★ "+Loc.RoleName(Role.Director),x+46,y+16,16,Gold,0,limit:175);
            Type(tip,x+width-12,y+16,13,ready?Gold:Paper,1,limit:155);
            double w=(width-58)/Math.Max(1.0,dir.Maximum);
            for(int i=0;i<dir.Maximum;++i)
                Box(x+46+i*w,y+30,Math.Max(2,w-2.5),7,i<dir.Health?(hit?White:tone):0x412e4f,3);
            if(ready) Box(x+46,y+40,(width-60)*Math.Min(1,Math.Max(0,(dir.ImpactAt-state.Tick)/
                (double)Manager.Duration(dir.Attack))),3.5,Gold,1.8);
            return true;
        }

        private bool FightBanner(int offset=0)
        {
            if(fx.Showdown==null) return false;
            var room=fx.Showdown.Floor(player.Floor);
            if(fx.Showdown.Kit(slot).RailAt!=0) return false;
            if(DirectorBanner(offset)) return true;
            int id=MainThreat(room);
            if(id<0) return false;
            var foe=room.Actor(id);
            Role role=room.Job(id);
            bool chief=id==1;
            bool ready=foe.Attack!=Strike.Waiting;
            int tone=chief?Coral:id==0?Lilac:RivalCostume.Accent[(int)role];
            bool hit=foe.HitAt!=0 && state.Tick-foe.HitAt<8;
            string tip=foe.Stunned>state.Tick?Loc.T("STUNNED!","被打断！"):
                foe.Attack==Strike.Seal && !room.Approved && foe.Aim.DistanceTo(fx.Tower.Map(player.Floor).Annex.Form)<1.43?
                    Loc.T("STEP OUT NOW!","快跑出红圈！"):
                id>1?Loc.RoleShortTip(role):
                foe.Attack==Strike.Report?Loc.T("SNAPPING PHOTO!","正在拍照！"):
                foe.Attack==Strike.Seal?Loc.T("OVERTIME STAMP!","盖加班章！"):
                foe.Attack==Strike.Pie?Loc.T("INCOMING PIE!","扔大饼！"):
                chief && room.Applause(state.Tick)?Loc.T("SHIELDED","护驾中"):
                chief && room.BossArchetype==BossKind.CeoMech && foe.Health*3<=foe.Maximum*2?Loc.T("996 SHIELD · CRACK IT!","996 护盾 · 重击破盾！"):
                chief && foe.Health*2<=foe.Maximum?Loc.T("ENRAGED · 3x PIE","发火 · 三连饼"):
                Loc.T("RMB to shoot","右键还击");
            double width=Math.Min(W-2*Left-480,368);
            double x=Mid-width*.5,y=Top+(Warning?(fx.IncidentFloor==player.Floor?74:44):0)+offset;
            Glass(x,y,width,46,ready?0x46162b:Deep,12,.90,tone);
            Disk(x+23,y+23,13,ready?tone:0x2b4a54);
            Arrow(x+23,y+23,PlayHints.Direction(player,foe.Position),.84,ready?Deep:tone);
            string bossTitle=chief && room.BossArchetype!=BossKind.Classic
                ? (room.BossArchetype==BossKind.CeoMech?"★ ":"")+Loc.BossArchetypeName(room.BossArchetype)
                : Loc.RoleName(role);
            Type(bossTitle,x+44,y+15,16,chief && room.BossArchetype==BossKind.CeoMech?Gold:tone,0,limit:175);
            Type(tip,x+width-12,y+15,13,ready?Gold:Paper,1,limit:160);
            double w=(width-56)/foe.Maximum;
            for(int i=0;i<foe.Maximum;++i)
                Box(x+44+i*w,y+29,Math.Max(2,w-3),7,i<foe.Health?(hit?White:tone):0x633f4d,3);
            if(ready) Box(x+44,y+39,(width-58)*Math.Min(1,Math.Max(0,(foe.ImpactAt-state.Tick)/
                (double)Manager.Duration(foe.Attack))),3.5,Gold,1.8);
            return true;
        }
    }
}
