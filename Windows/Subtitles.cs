using System;
using System.Collections.Generic;
using OffDuty.Play;
using OffDuty.Rules;

namespace OffDuty.Desktop
{
    internal struct SubtitleEntry
    {
        internal string Text;
        internal int BornTick;
        internal int ExpireTick;
        internal int Accent;
    }

    // Small bounded subtitle queue wired to significant game audio cues.
    // Tracks high-water ticks per cue channel so slow frames or toggling
    // subtitles back on never replay stale history.
    internal sealed class SubtitleQueue
    {
        internal const int MaxLines = 2;
        internal const int DurationTicks = 125; // ~2.5 s at 50 Hz
        internal const int FadeTicks = 25;      // ~0.5 s fade out

        private const int Paper = 0xf7eee0;
        private const int Gold = 0xffc749;
        private const int Green = 0x79f2be;
        private const int Blue = 0x77d7f4;
        private const int Coral = 0xff846d;
        private const int Lilac = 0xe6bfff;

        private readonly List<SubtitleEntry> lines = new List<SubtitleEntry>(4);
        private long roundId;
        private int lastTick = -1;
        private int lastFloor;
        private int lastRide;
        private int deliveredTick, recallTick, mutedTick, trainTick, stoppedTick, waxTick, loadTick, rescueTick, dropTick;
        private int toyTick;
        private int firedTick, hitTick, hurtTick, signedTick, doorTick, railTick, clashTick;
        private int storyTick, eventTick, chuteTick, featureTick;
        private int bossWindTick, bossOutTick, snitchWindTick, snitchOutTick;
        private int directorWindTick, directorImpactTick, directorOutTick;
        private int leftWindTick, leftOutTick, rightWindTick, rightOutTick;

        internal void Clear()
        {
            lines.Clear();
            roundId = 0;
            lastTick = -1;
            lastFloor = lastRide = 0;
            eventTick = storyTick = 0;
            ResetFloorTrackers();
        }

        internal void ClearLines()
        {
            lines.Clear();
        }

        private void ResetFloorTrackers()
        {
            deliveredTick = recallTick = mutedTick = trainTick = stoppedTick = waxTick = loadTick = rescueTick = dropTick = 0;
            toyTick = 0;
            firedTick = hitTick = hurtTick = signedTick = doorTick = railTick = clashTick = 0;
            chuteTick = featureTick = 0;
            bossWindTick = bossOutTick = snitchWindTick = snitchOutTick = 0;
            directorWindTick = directorImpactTick = directorOutTick = 0;
            leftWindTick = leftOutTick = rightWindTick = rightOutTick = 0;
        }

        internal void Push(int tick, string text, int accent = Paper)
        {
            if (string.IsNullOrEmpty(text)) return;
            Prune(tick);
            for (int i = 0; i < lines.Count; ++i)
            {
                if (lines[i].Text == text)
                {
                    lines.RemoveAt(i);
                    break;
                }
            }
            lines.Add(new SubtitleEntry
            {
                Text = text,
                BornTick = tick,
                ExpireTick = tick + DurationTicks,
                Accent = accent
            });
            while (lines.Count > MaxLines) lines.RemoveAt(0);
        }

        internal int CopyActive(int tick, SubtitleEntry[] target)
        {
            Prune(tick);
            int n = Math.Min(lines.Count, target.Length);
            for (int i = 0; i < n; ++i) target[i] = lines[i];
            return n;
        }

        internal static double AlphaOf(SubtitleEntry entry, int tick, bool reducedMotion)
        {
            int remain = entry.ExpireTick - tick;
            if (remain <= 0) return 0;
            if (reducedMotion || remain >= FadeTicks) return 1;
            return Math.Max(0, Math.Min(1, remain / (double)FadeTicks));
        }

        private void Prune(int tick)
        {
            for (int i = lines.Count - 1; i >= 0; --i)
                if (lines[i].ExpireTick <= tick) lines.RemoveAt(i);
        }

        internal void Observe(Snapshot state, OfficeEffects fx, PlayerBody viewer, int slot, bool enabled, int floorSince)
        {
            if (state == null || fx == null || state.Finished)
            {
                lines.Clear();
                return;
            }
            int now = state.Tick;
            if (now <= 0 || state.RoundId != roundId || now < lastTick)
            {
                Clear();
                roundId = state.RoundId;
                lastTick = now;
                lastFloor = viewer.Floor;
                lastRide = viewer.RideTicks;
                return;
            }
            if (now == lastTick)
            {
                if (!enabled) lines.Clear();
                return;
            }
            bool inTower = fx.Tower != null;
            bool moved = inTower && lastFloor != viewer.Floor;
            bool depart = inTower && viewer.RideTicks > LiftRide.Opening && lastRide == 0;
            bool arrive = inTower && moved && viewer.RideTicks > 0 && viewer.RideTicks <= LiftRide.Opening;
            if (moved) ResetFloorTrackers();
            int from = Math.Max(1, Math.Max(lastTick + 1, floorSince));
            lastTick = now;
            lastFloor = viewer.Floor;
            lastRide = viewer.RideTicks;
            if (!enabled)
            {
                lines.Clear();
                return;
            }
            Prune(now);

            if (depart) Push(now, "[电梯门关]", Blue);
            if (arrive)
            {
                lines.Clear();
                Push(now, "[电梯到站 · 开门]", Green);
            }
            if (inTower && viewer.RideTicks > 0) return;

            int floor = inTower ? viewer.Floor : -1;
            ObserveCue(fx, Cue.Recall, floor, from, now, ref recallTick, "[手机响铃 · “在吗？”]", Coral);
            ObserveCue(fx, Cue.Muted, floor, from, now, ref mutedTick, "[手机已静音]", Green);
            ObserveCue(fx, Cue.Train, floor, from, now, ref trainTick, "[转椅列队滑过]", Gold);
            ObserveCue(fx, Cue.Stopped, floor, from, now, ref stoppedTick, "[椅子列队停下]", Green);
            ObserveCue(fx, Cue.Wax, floor, from, now, ref waxTick, "[地面打蜡警示]", Gold);
            ObserveCue(fx, Cue.Load, floor, from, now, ref loadTick, "[咔哒 · 装车坐稳]", Paper);
            ObserveCue(fx, Cue.Rescue, floor, from, now, ref rescueTick, "[小叶扶住同事]", Green);
            ObserveCue(fx, Cue.Drop, floor, from, now, ref dropTick, "[同事滑下推车]", Gold);
            ObserveCue(fx, Cue.Delivered, floor, from, now, ref deliveredTick, "[绿梯盖章 · 叮]", Green);

            if (inTower) ObserveToys(fx.Tower.Feedback, viewer.Floor, from, now);
            if (fx.Showdown != null) ObserveShowdown(fx.Showdown, viewer.Floor, slot, from, now);
        }

        private void ObserveCue(OfficeEffects fx, Cue flag, int floor, int from, int now,
            ref int highWater, string caption, int accent)
        {
            var pulse = fx.Latest(flag, floor);
            if ((pulse.Flags & flag) != 0 && pulse.Tick >= from && pulse.Tick > highWater)
            {
                highWater = pulse.Tick;
                Push(now, caption, accent);
            }
        }

        private void ObserveToys(IList<ToyFeedback> events, int floor, int from, int now)
        {
            int latest = toyTick;
            for (int i = 0; i < events.Count; ++i)
            {
                var e = events[i];
                if (e.Floor != floor || e.Tick < from || e.Tick <= toyTick) continue;
                if (e.Tick > latest) latest = e.Tick;
                switch (e.Kind)
                {
                    case ToyCue.WindStamp: Push(now, "[顺风进绿梯 · 盖章]", Green); break;
                    case ToyCue.BounceStamp: Push(now, "[反弹进绿梯 · 盖章]", Green); break;
                    case ToyCue.Catch: Push(now, "[稳稳接住滑椅]", Green); break;
                    case ToyCue.Relay: Push(now, "[接力滑椅]", Gold); break;
                    case ToyCue.Sofa: Push(now, "[沙发弹射]", Gold); break;
                    case ToyCue.Fan: Push(now, "[风道气流呼啸]", Blue); break;
                }
            }
            toyTick = latest;
        }

        private void ObserveShowdown(ShowdownFrame showdown, int floor, int slot, int from, int now)
        {
            var kit = showdown.Kit(slot);
            var room = showdown.Floor(floor);

            if (kit.FiredAt >= from && kit.FiredAt > firedTick)
            {
                firedTick = kit.FiredAt;
                Push(now, WeaponCaption(kit.Weapon), Paper);
            }
            if (kit.HitAt >= from && kit.HitAt > hitTick)
            {
                hitTick = kit.HitAt;
                Push(now, "[命中反派 · 砰]", Gold);
            }
            if (kit.HurtAt >= from && kit.HurtAt > hurtTick)
            {
                hurtTick = kit.HurtAt;
                Push(now, kit.Hurt(now) ? "[中招 · 加班减速]" : "[护盾挡下攻击]", kit.Hurt(now) ? Coral : Green);
            }
            if (room.SignedAt >= from && room.SignedAt > signedTick)
            {
                signedTick = room.SignedAt;
                Push(now, room.Forged ? "[黄金甩锅代签 · 咔嚓]" : "[老板批准下班 · 盖章]", Green);
            }
            if (room.DoorTick >= from && room.DoorTick != room.SignedAt && room.DoorTick > doorTick)
            {
                doorTick = room.DoorTick;
                Push(now, "[文件柜暗门滑开]", Gold);
            }
            if (kit.RailAt >= from && kit.RailAt > railTick)
            {
                railTick = kit.RailAt;
                Push(now, "[摄影滑轨启动]", Green);
            }
            if (showdown.EventAt >= from && showdown.EventAt > eventTick && showdown.BigEvent != BigEventKind.None)
            {
                eventTick = showdown.EventAt;
                switch (showdown.BigEvent)
                {
                    case BigEventKind.TeamBuilding: Push(now, "[礼炮 · 全员紧急团建！]", Gold); break;
                    case BigEventKind.FireDrill: Push(now, "[警报鸣响 · 全楼消防演习]", Coral); break;
                    case BigEventKind.YearEndAudit: Push(now, "[钟声 · 年终突击检查，KPI 总监空降]", Lilac); break;
                }
            }
            if (kit.StoryAt >= from && kit.StoryAt > storyTick)
            {
                storyTick = kit.StoryAt;
                string storyCaption = StoryCaption(kit.Story);
                if (storyCaption != null)
                {
                    int col = kit.Story == Bulletin.DirectorIn || kit.Story == Bulletin.AuditLaser || kit.Story == Bulletin.AuditWave
                        ? Coral : kit.Story == Bulletin.ChuteSend || kit.Story == Bulletin.ChuteDrop || kit.Story == Bulletin.RotorWind
                        ? Blue : kit.Story == Bulletin.DirectorDown || kit.Story == Bulletin.JetBoost ? Green : Gold;
                    Push(now, storyCaption, col);
                }
            }
            if (room.ChuteAt >= from && room.ChuteAt > chuteTick)
            {
                chuteTick = room.ChuteAt;
                Push(now, "[呼——中庭跨层滑道直降]", Blue);
            }
            if (room.FeatureAt >= from && room.FeatureAt > featureTick && room.Number == 50)
            {
                featureTick = room.FeatureAt;
                Push(now, "[直升机螺旋桨强风呼啸]", Blue);
            }
            ObserveManager(room.Snitch, false, from, now, ref snitchWindTick, ref snitchOutTick);
            ObserveManager(room.Boss, true, from, now, ref bossWindTick, ref bossOutTick);
            if (showdown.DirectorFloor == floor && showdown.Director.Maximum > 0)
                ObserveDirector(showdown.Director, from, now);
            ObserveDeputy(room.Left, from, now, ref leftWindTick, ref leftOutTick);
            ObserveDeputy(room.Right, from, now, ref rightWindTick, ref rightOutTick);

            if (room.ClashAt >= from && room.ClashAt > clashTick)
            {
                clashTick = room.ClashAt;
                switch (room.Clash)
                {
                    case Mishap.Credit: Push(now, "[抢功精抢走滑椅]", Gold); break;
                    case Mishap.Photo: Push(now, "[快门咔嚓 · 拍到反派]", Gold); break;
                    case Mishap.Deflect: Push(now, "[哐当 · 甩锅反弹]", Gold); break;
                    case Mishap.Charge: Push(now, "[咚 · 卷王撞飞]", Gold); break;
                    case Mishap.Taped: Push(now, "[嘶啦 · 胶带五花大绑]", Gold); break;
                    case Mishap.Ricochet: Push(now, "[叮当 · 金锅连环反弹]", Gold); break;
                    case Mishap.Rocket: Push(now, "[轰——火箭转椅撞飞反派]", Gold); break;
                    case Mishap.Foam: Push(now, "[噗呲 · 灭火泡沫滑倒追兵]", Blue); break;
                    case Mishap.Chute: Push(now, "[呼——跨层滑道直降]", Blue); break;
                    case Mishap.Director: Push(now, "[警报 · KPI 总监查岗]", Coral); break;
                }
            }
        }

        private void ObserveDirector(Manager dir, int from, int now)
        {
            if (dir.WindUp >= from && dir.WindUp > directorWindTick && dir.Attack != Strike.Waiting)
            {
                directorWindTick = dir.WindUp;
                Push(now, dir.Attack == Strike.Audit ? "[KPI 总监蓄力审计冲击波]" : "[KPI 总监举起激光笔瞄准]", Coral);
            }
            if (dir.Impact >= from && dir.Impact > directorImpactTick)
            {
                directorImpactTick = dir.Impact;
                bool wave = dir.Impact - dir.WindUp == Manager.Duration(Strike.Audit);
                Push(now, wave ? "[轰——KPI 审计红圈爆发]" : "[滋——KPI 三联激光扫射]", Coral);
            }
            if (dir.OutAt >= from && dir.OutAt > directorOutTick)
            {
                directorOutTick = dir.OutAt;
                Push(now, "[KPI 总监被打跑 · 爆出大奖！]", Green);
            }
        }

        private static string StoryCaption(Bulletin story)
        {
            switch (story)
            {
                case Bulletin.BuyMod: return "[叮咚 · 售货机购买武器改装]";
                case Bulletin.BuyMobility: return "[叮咚 · 售货机购买机动改装]";
                case Bulletin.BuySupply: return "[叮咚 · 售货机购买应急补给]";
                case Bulletin.ComboStun: return "[改装组合解锁 · 定身枪！]";
                case Bulletin.ComboPan: return "[改装组合解锁 · 连续反弹神锅！]";
                case Bulletin.ComboChair: return "[改装组合解锁 · 火箭座椅！]";
                case Bulletin.ComboCart: return "[改装组合解锁 · 喷射推车！]";
                case Bulletin.JetBoost: return "[噗呲——灭火器泡沫喷射加速]";
                case Bulletin.DriftPad: return "[滋啦 · 漂移充电桩充能]";
                case Bulletin.ChuteSend: return "[呼——送进中庭跨层滑道]";
                case Bulletin.ChuteDrop: return "[咚 · 跨层滑道同事落地]";
                case Bulletin.RotorWind: return "[呼呼 · 屋顶螺旋桨强风]";
                case Bulletin.CrossHelp: return "[跨层支援 · 奖金到账]";
                case Bulletin.DirectorIn: return "[警报 · KPI 总监空降本层]";
                case Bulletin.DirectorDown: return "[KPI 总监落荒而逃！]";
                case Bulletin.AuditLaser: return "[滋——被 KPI 激光扫中]";
                case Bulletin.AuditWave: return "[轰——KPI 审计冲击波]";
                case Bulletin.Taped: return "[嘶啦 · 胶带定身命中]";
                default: return null;
            }
        }

        private void ObserveManager(Manager actor, bool boss, int from, int now, ref int windHigh, ref int outHigh)
        {
            if (actor.Maximum == 0) return;
            if (actor.WindUp >= from && actor.WindUp > windHigh && actor.Attack != Strike.Waiting)
            {
                windHigh = actor.WindUp;
                if (!boss) Push(now, "[告密精举起手机拍照]", Lilac);
                else if (actor.Attack == Strike.Seal) Push(now, "[老板举起加班红章]", Coral);
                else Push(now, "[老板准备扔大饼]", Coral);
            }
            if (actor.OutAt >= from && actor.OutAt > outHigh)
            {
                outHigh = actor.OutAt;
                Push(now, boss ? "[画饼老板被打跑了]" : "[告密精溜走了]", Green);
            }
        }

        private void ObserveDeputy(Deputy deputy, int from, int now, ref int windHigh, ref int outHigh)
        {
            if (deputy.Role == Role.None) return;
            var body = deputy.Body;
            if (body.Attack == Strike.Trick && body.WindUp >= from && body.WindUp > windHigh)
            {
                windHigh = body.WindUp;
                switch (deputy.Role)
                {
                    case Role.Flatter: Push(now, "[马屁精鼓掌护驾]", Gold); break;
                    case Role.Blame: Push(now, "[甩锅王举锅准备]", Gold); break;
                    case Role.Meeting: Push(now, "[会议狂魔摇铃开会]", Lilac); break;
                    case Role.Monitor: Push(now, "[监控狂架起镜头]", Lilac); break;
                    case Role.Overtime: Push(now, "[卷王蓄力冲刺]", Coral); break;
                }
            }
            if (body.OutAt >= from && body.OutAt > outHigh)
            {
                outHigh = body.OutAt;
                Push(now, "[" + OfficeComedy.Name(deputy.Role) + "退场]", Green);
            }
        }

        private static string WeaponCaption(Weapon weapon)
        {
            switch (weapon)
            {
                case Weapon.Stapler: return "[订书机连发]";
                case Weapon.Cannon: return "[公章重炮轰鸣]";
                case Weapon.Shredder: return "[碎纸喷筒喷射]";
                case Weapon.Pan: return "[甩出黄金锅]";
                default: return "[扔出废稿纸团]";
            }
        }
    }
}
