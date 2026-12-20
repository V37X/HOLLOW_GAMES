using System;
using System.Text;

namespace HollowLiving.AI
{
    public enum ReactionKind { Listen, Greet, Agree, Question, Thanks, Concern, Point, Think }

    public readonly struct CompanionIntent
    {
        public readonly ReactionKind Reaction;
        public readonly string Activity;
        public CompanionIntent(ReactionKind reaction,string activity="")
        { Reaction=reaction; Activity=activity; }

        // Conservative local matching for common Arabic and English phrases.
        public static CompanionIntent Parse(string input)
        {
            string text=Normalize(input);
            bool Has(string phrase) => (" "+text+" ").Contains(" "+Normalize(phrase)+" ");
            bool Any(params string[] phrases) => Array.Exists(phrases,Has);
            bool negative=Any("لا","لات","لازم لا","مو","ما ابي","ما ابغى","dont","don't","do not","never");
            bool request=Any("اجلس","اجلسي","تجلس","تجلسين","اقعد","اقعدي","تقعد","اقرا","اقرأ","اقري","تقرا","امش","امشي","تمشى","تمشي","روح","روحي","تروح",
                "تعال","تعالي","شاهد","شوف","تابع","وقف","توقف","sit","read","walk","go","watch","look","come","stop");
            bool directed=false;
            foreach(string prefix in new[]{"اجلس","اجلسي","اقعد","اقعدي","اقرا","اقرأ","اقري","امش","امشي","تمشى","روح","روحي","تعال","تعالي","شاهد","شوف","تابع","وقف","توقف","sit","read","walk","go","watch","look","come","stop","please","can you","could you","would you","ممكن","لو سمحت","لو سمحتي","ابي منك","ابغى منك"})
            {
                string p=Normalize(prefix);
                if(text==p || text.StartsWith(p+" ",StringComparison.Ordinal)) { directed=true; break; }
            }
            // Questions about an activity and negated requests should not move the character.
            bool explanation=Any("كيف","ليش","لماذا","متى","how","why","when","what");
            string activity="";
            if(request && directed && !negative && !explanation)
            {
                if(Any("وقف","توقف","stop")) activity="Idle";
                else if(Any("تعال","تعالي","come")) activity="Follow";
                else if(Any("اجلس","اجلسي","تجلس","تجلسين","اقعد","اقعدي","تقعد","sit")) activity="Sit";
                else if(Any("اقرا","اقرأ","اقري","تقرا","read","كتاب")) activity="Read";
                else if(Any("تلفاز","التلفاز","التلفزيون","للتلفزيون","للتلفاز","tv","watch tv")) activity="Watch";
                else if(Any("مطبخ","المطبخ","للمطبخ","kitchen")) activity="Kitchen";
                else if(Any("نافذة","النافذة","للنافذة","الشباك","شباك","للشباك","window")) activity="Window";
                else if(Any("امش","امشي","تمشى","تمشي","walk","explore")) activity="Explore";
            }
            ReactionKind reaction;
            if(Any("مرحبا","اهلا","هلا","السلام عليكم","hello","hi","hey")) reaction=ReactionKind.Greet;
            else if(Any("شكرا","شكراً","مشكور","thanks","thank you")) reaction=ReactionKind.Thanks;
            else if(Any("حزين","زعلان","متضايق","تعبان","قلقان","خايف","sad","upset","worried","scared")) reaction=ReactionKind.Concern;
            else if(explanation || (input??"").Contains("?") || (input??"").Contains("؟")) reaction=ReactionKind.Question;
            else if(Any("نعم","اي","ايوه","تمام","صح","اوكي","yes","okay","ok","right")) reaction=ReactionKind.Agree;
            else if(activity=="Window" || activity=="Kitchen" || activity=="Watch") reaction=ReactionKind.Point;
            else if(negative) reaction=ReactionKind.Think;
            else reaction=ReactionKind.Listen;
            return new CompanionIntent(reaction,activity);
        }
        private static string Normalize(string value)
        {
            var result=new StringBuilder();
            foreach(char c in (value??"").ToLowerInvariant())
            {
                if(c=='ـ' || (c>='\u064B' && c<='\u065F') || c=='\u0670') continue;
                char n=c=='أ'||c=='إ'||c=='آ' ? 'ا' : c=='ى' ? 'ي' : c;
                if(char.IsLetterOrDigit(n) || n=='\'') result.Append(n);
                else result.Append(' ');
            }
            return string.Join(" ",result.ToString().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
