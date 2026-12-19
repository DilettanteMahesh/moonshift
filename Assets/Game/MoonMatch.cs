using System;
using System.Collections.Generic;
using System.Linq;

public sealed class MoonMatch {
 public enum Role { Villager, Seer, Doctor, Wolf }
 public enum Phase { Day, Ballot, VoteResult, Night, End }
 public enum Winner { None, Village, Wolves, Draw }
 public static readonly string[] Names={"You","Jules","Mina","Cal","Inez","Sol"};
 public readonly MoonTrace Trace;
 readonly float[,] doubt=new float[6,6]; readonly float[] pressure=new float[6];
 readonly float[] caution=new float[6];
 readonly int[] votes=new int[6], order=new int[5], ballotReads=new int[6];
 int voteCursor; bool defended;
 public int Deflected{get;private set;}
 public bool CanDefend=>Living(0)&&!defended&&(Stage==Phase.Day||Stage==Phase.Ballot);
 public int LiveVote(int i)=>votes[i];
 public int Count(int target)=>votes.Count(v=>v==target);
 public string Voters(int target)=>string.Join(", ",Enumerable.Range(0,6).Where(i=>votes[i]==target).Select(i=>Names[i]));
 public int LivingBallots=>Enumerable.Range(0,6).Count(i=>Living(i)&&votes[i]>=0);
 static readonly string[][] Accuse={
  new[]{"Put them on the ballot.","I want a straight answer."},
  new[]{"Something about their story smells burnt.","I'd keep them away from my kitchen."},
  new[]{"Not proof, but that's where I'd start.","Slow down. Question this one."},
  new[]{"I'd bet my toolbox on it.","Well, that's not suspicious at all."},
  new[]{"That's my vote unless someone gives me better evidence.","Let's put the pressure here."},
  new[]{"Watch who they try to protect.","I'd like to hear their story twice."}};
 static readonly string[][] Defend={
  new[]{"I'm backing them for now.","That accusation is thin."},
  new[]{"Leave them be. Pick a better suspect.","I'm not serving them up just yet."},
  new[]{"I don't buy the case against them.","Give them a chance to answer."},
  new[]{"That's a reach, even for this place.","Not the one I'd boot."},
  new[]{"No. We need stronger evidence than that.","Keep them off the ballot for now."},
  new[]{"This feels like a distraction.","I'm not voting there without more."}};
 public sealed class Line {
  public readonly int Actor,Target,Day; public readonly string Kind,Text; public readonly bool Local;
  public Line(int actor,int target,int day,string kind,string text,bool local){Actor=actor;Target=target;Day=day;Kind=kind;Text=text;Local=local;}
 }
 readonly Random rng;
 readonly Role[] roles=new Role[6];
 readonly bool[] alive=Enumerable.Repeat(true,6).ToArray();
 readonly int[,] evidence=new int[6,6];
 readonly int[] stances=new int[6], stanceTo=new int[6], lastVotes=new int[6];
 readonly List<Line> feed=new List<Line>();
 public IReadOnlyList<Line> Feed=>feed;
 public int Round{get;private set;}=1;
 public Phase Stage{get;private set;}
 public Winner Result{get;private set;}
 public int Eliminated{get;private set;}=-1;
 public int NightVictim{get;private set;}=-1;
 public int DecisionCount{get;private set;}
 public bool Tied{get;private set;}
 public string ResultText{get;private set;}
 public Role MyRole=>roles[0];
 public bool MyTeamWon=>Result==Winner.Wolves&&roles[0]==Role.Wolf||Result==Winner.Village&&roles[0]!=Role.Wolf;
 public int AliveCount=>alive.Count(x=>x);
 public bool Living(int i)=>i>=0&&i<6&&alive[i];
 public bool KnownRole(int i)=>i==0||!Living(i)||Stage==Phase.End;
 public Role ShownRole(int i){if(i<0||i>=6||!KnownRole(i))throw new InvalidOperationException("Role is private.");return roles[i];}
 public int PrivateCheck(int i)=>evidence[0,i];
 public int LastVote(int i)=>lastVotes[i];
 public MoonMatch(int seed,bool first=false,Role? requested=null,bool log=false){
  rng=new Random(seed);if(log)Trace=new MoonTrace(seed);
  var deck=new List<Role>{Role.Wolf,Role.Seer,Role.Doctor,Role.Villager,Role.Villager,Role.Villager};
  Role? fixedSeat=first?Role.Villager:requested;
  if(fixedSeat.HasValue)deck.Remove(fixedSeat.Value);
  for(int i=deck.Count-1;i>0;i--){int j=rng.Next(i+1);var t=deck[i];deck[i]=deck[j];deck[j]=t;}
  if(fixedSeat.HasValue){roles[0]=fixedSeat.Value;deck.CopyTo(roles,1);}else deck.CopyTo(roles);
  for(int a=0;a<6;a++){caution[a]=.45f+(float)rng.NextDouble()*.7f;if(a>0)Trace?.Agent(a,"role",roles[a].ToString()); for(int j=0;j<6;j++)doubt[a,j]=(float)rng.NextDouble()*.42f;}
  Trace?.Main("match","Six seats; one wolf; isolated memories initialized.");BeginDay();
 }
 void Add(int actor,int target,string kind,string line,bool ai=false){
  feed.Add(new Line(actor,target,Round,kind,line,ai));

  Trace?.Main(kind,(actor<0?"Table":Names[actor])+(target<0?"":" -> "+Names[target])+": "+((kind=="CHAT"||ai)?"Spoken text not written to live logs.":line)+(ai?" [local model]":""));
  if(actor>0)Trace?.Agent(actor,"speak",kind+(target<0?"":" seat "+target)+(ai?" [local model]":" [rules]"));
 }
 void BeginDay(){
  Stage=Phase.Day;Eliminated=-1;Tied=false;defended=false;Deflected=0;for(int n=0;n<6;n++){votes[n]=-2;Nudge(n,-.82f);}
  for(int a=0;a<6;a++)for(int k=0;k<6;k++)doubt[a,k]*=.78f;
  for(int i=0;i<6;i++){stances[i]=0;stanceTo[i]=-1;if(Round==1)lastVotes[i]=-1;}
  Add(-1,-1,"DAWN",Round==1?"The bridge is closed. Someone at this table is a wolf.":NightVictim>=0?Names[NightVictim]+" did not make it to breakfast.":"Everyone made it through the night.");
  var bots=Enumerable.Range(1,5).Where(Living).ToList();
  if(bots.Count>0){
   int a=bots[rng.Next(bots.Count)];Script(a);
   bots.Remove(a);if(bots.Count>0)Script(bots[rng.Next(bots.Count)]);
  }
 }
 public void MakePublic(int i,bool defend){
  if(Stage==Phase.Day&&Living(0)&&Living(i)&&i!=0){Move(0,defend?"DEFEND":"SUSPECT",i,false);if(feed.Count<65)React(i);}
 }
 void React(int to){
  if(!Living(to))return;
  int a=Enumerable.Range(1,5).Where(i=>Living(i)&&i!=to).OrderBy(i=>rng.Next()).FirstOrDefault();
  if(a==0)return;
  bool sway=roles[a]==Role.Wolf||evidence[a,to]==1||stances[0]==1&&a%2==0;
  if(evidence[a,to]==-1)sway=false;
  Move(a,sway?"SUSPECT":"DEFEND",to,false);
 }
 public bool Apply(int who,string reply){
  if((Stage!=Phase.Day&&Stage!=Phase.Ballot)||who<1||!Living(who)||string.IsNullOrEmpty(reply)||reply.Length>18)return false;
  var p=reply.Split('|');
  if(p.Length!=2||!int.TryParse(p[1],out int target))return false;
  return Move(who,p[0],target,true);
 }
 bool Move(int who,string kind,int target,bool local,string speech=null){
  if(kind=="WAIT"){
   if(target!=0||!Living(who))return false;
   stances[who]=0;stanceTo[who]=-1;
   Add(who,-1,kind,"I'll hear one more person out before I pick a side.",local);
  } else {
   if((kind!="SUSPECT"&&kind!="DEFEND")||!Living(who)||!Living(target)||who==target)return false;
   bool reversal=stanceTo[who]==target&&stances[who]!=0&&stances[who]!=(kind=="SUSPECT"?1:-1);
   stances[who]=kind=="SUSPECT"?1:-1;stanceTo[who]=target;
   for(int a=1;a<6;a++)if(a!=who&&Living(a)){
    float change=(reversal?.63f:.23f)*caution[a];
    if(reversal)doubt[a,who]=Clamp(doubt[a,who]+change);
    if(a!=target)doubt[a,target]=Clamp(doubt[a,target]+stances[who]*change*(a%2==0?.72f:1.05f));
    Trace?.Agent(a,"observe",Names[who]+" "+kind+" "+Names[target]+(reversal?"; detected reversal":""));
   }
   if(who>0&&Stage==Phase.Ballot&&votes[who]!=-2){votes[who]=Choose(who);Trace?.Agent(who,"reconsider","Now votes for seat "+votes[who]);}
   var s=kind=="SUSPECT"?Accuse:Defend;
   string line=s[who][rng.Next(s[who].Length)];
   var previous=feed.LastOrDefault(e=>e.Day==Round&&(e.Kind=="SUSPECT"||e.Kind=="DEFEND"||e.Kind=="SWITCH"));
   if(who>0&&reversal)line="I changed my mind about "+Names[target]+". The earlier argument no longer adds up.";
   else if(who>0&&previous!=null&&previous.Actor==target&&previous.Target==who&&kind=="SUSPECT")line="Your accusation against me doesn't answer my question. What did you see?";
   else if(who>0&&previous!=null&&previous.Target==target&&previous.Actor!=who&&previous.Kind!=kind)line="I disagree with "+Names[previous.Actor]+". "+line;
   else if(who>0&&kind=="SUSPECT"&&lastVotes[target]==who)line=Names[target]+" voted for me last round. I want to know why.";
   Nudge(target,kind=="SUSPECT"?.59f:-.46f); Add(who,target,kind,speech??line,local);
  }
  if(local)DecisionCount++;
  return true;
 }
 static float Clamp(float x)=>Math.Max(-4,Math.Min(4,x));
 public bool DefendMe(bool challenge=false){
  if(!CanDefend)return false;
  defended=true;
  int strongest=Enumerable.Range(1,5).Where(i=>Living(i)&&(stanceTo[i]==0&&stances[i]>0||votes[i]==0)).OrderByDescending(i=>doubt[0,i]).DefaultIfEmpty(-1).First();
  if(challenge&&strongest<1){defended=false;return false;}
  Add(0,challenge?strongest:-1,challenge?"CHALLENGE":"DEFENSE",challenge?"You keep calling me a wolf. What did you actually see?":"You're treating a guess as proof. Check the votes before blaming me.");
  Deflected=0;
  for(int a=1;a<6;a++)if(Living(a)){
   if(evidence[a,0]==1){Trace?.Agent(a,"defense_rejected","My private seer check outweighs the defense.");continue;}
   if(a==strongest&&challenge){doubt[a,0]=Clamp(doubt[a,0]+.25f);Trace?.Agent(a,"defense_rejected","I was challenged; I stand by my suspicion.");continue;}
   float change=challenge?2.7f:3.4f;
   doubt[a,0]=Clamp(doubt[a,0]-change*caution[a]);
   if(challenge)doubt[a,strongest]=Clamp(doubt[a,strongest]+1.55f*caution[a]);
   Trace?.Agent(a,"memory","Revised suspicion about you to "+doubt[a,0].ToString("0.00")+" after hearing your defense.");
   if(Stage==Phase.Ballot&&votes[a]==0){
    int n=Choose(a);if(n!=0&&n>=0){votes[a]=n;Deflected++;Trace?.Agent(a,"vote_changed","0 -> "+n+" after the defense.");Add(a,n,"SWITCH","I'm changing my ballot after that defense.");}
   }
  }
  return true;
 }
 public string Mood(int seat)=>pressure[seat]>=2.1f?"Rattled":pressure[seat]>=.95f?"Suspicious":"Calm";
 void Nudge(int seat,float amount){
  if(seat<0||seat>=6||!Living(seat))return;
  string before=Mood(seat);pressure[seat]=Math.Max(0,Math.Min(3.4f,pressure[seat]+amount));
  if(before!=Mood(seat)&&seat>0)Trace?.Agent(seat,"mood",before+" -> "+Mood(seat)+" after public pressure changed.");
 }
 readonly List<Line>[] whispers=Enumerable.Range(0,6).Select(_=>new List<Line>()).ToArray();
 public IReadOnlyList<Line> WhisperFeed(int seat)=>seat>0&&seat<6?(IReadOnlyList<Line>)whispers[seat]:Array.Empty<Line>();
 public bool PlayerWhispers(int seat,string text){
  if(Stage!=Phase.Day||!Living(0)||seat==0||!Living(seat)||string.IsNullOrWhiteSpace(text)||text.Length>148)return false;
  whispers[seat].Add(new Line(0,seat,Round,"WHISPER",text.Trim(),false));
  Trace?.Agent(seat,"whisper","Received a private message from the human; text not retained in logs.");
  return true;
 }
 public string WhisperView(int seat,string playerMessage){
  var room=DialogueView(seat,"");
  string thread=string.Join("\n",WhisperFeed(seat).Reverse().Take(6).Reverse().Select(x=>Names[x.Actor]+": "+x.Text));
  return "This reply is private to the human, not a public announcement. Answer this newest whisper directly, be specific and do not repeat earlier lines. Human's question: "+playerMessage+"\nYour private conversation with the human only:\n"+thread+"\n"+room;
 }
 public bool ApplyWhisper(int seat,string move,string text,string basis){
  if(Stage!=Phase.Day||!Living(0)||seat==0||!Living(seat)||string.IsNullOrWhiteSpace(text)||text.Length>142||Repeat(seat,text,true))return false;
  whispers[seat].Add(new Line(seat,0,Round,"PRIVATE REPLY",text,true));
  string why=CheckBasis(seat,0,basis);
  if(evidence[seat,0]!=1&&evidence[seat,0]!=-1){
   if(move=="SUSPECT|0")doubt[seat,0]=Clamp(doubt[seat,0]+.48f);
   if(move=="DEFEND|0")doubt[seat,0]=Clamp(doubt[seat,0]-.48f);
  }
  Trace?.Agent(seat,"decision_chat","Private reply to the human. "+why+" No public move was made.");
  DecisionCount++;return true;
 }
 bool Repeat(int actor,string value,bool privateLane){
  if(string.IsNullOrWhiteSpace(value))return true;
  var f=privateLane?(IEnumerable<Line>)WhisperFeed(actor):Feed.Where(l=>l.Actor==actor&&l.Day==Round);
  string Key(string t)=>new string(t.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
  var k=Key(value);
  return k.Length==0||f.Where(l=>l.Actor==actor).Reverse().Take(8).Any(l=>Key(l.Text)==k);
 }
 string CheckBasis(int actor,int target,string basis){
  if(basis=="VOTE"&&target>=0&&target<6&&lastVotes[target]>=0)return "Model cited a real prior ballot: "+Names[target]+" voted for "+Names[lastVotes[target]]+".";
  if(basis=="CONTRADICTION"&&target>=0&&target<6&&Feed.Where(l=>l.Actor==target&&l.Day==Round&&(l.Kind=="SUSPECT"||l.Kind=="DEFEND")).GroupBy(l=>l.Target).Any(g=>g.Select(l=>l.Kind).Distinct().Count()>1))return "Model cited a real reversal by "+Names[target]+".";
  if(basis=="PRESSURE"&&Mood(actor)!="Calm")return "Model cited the NPC's current "+Mood(actor).ToLowerInvariant()+" mood.";
  return "Model offered no verified concrete evidence; treated as conversational judgment.";
 }

 public bool PlayerSays(int to,string text){
  if(Stage!=Phase.Day||!Living(0)||!Living(to)||to==0||string.IsNullOrWhiteSpace(text)||text.Length>148)return false;
  Add(0,to,"CHAT",text.Trim());return true;
 }
 public string DialogueView(int actor,string playerMessage){
  if(actor<1||!Living(actor)||Stage!=Phase.Day)throw new InvalidOperationException("Wrong speaker or phase.");
  var seats=string.Join(", ",Enumerable.Range(0,6).Where(Living).Select(i=>i+"="+Names[i]));
  var top=Enumerable.Range(0,6).Where(i=>i!=actor&&Living(i)).OrderByDescending(i=>(evidence[actor,i]==1?20:evidence[actor,i]==-1?-20:doubt[actor,i])+(stanceTo[actor]==i?stances[actor]:0)).DefaultIfEmpty(-1).First();
  var recent=string.Join("\n",feed.Where(x=>x.Day==Round).Reverse().Take(7).Reverse().Select(x=>(x.Actor<0?"Table":Names[x.Actor])+(x.Target>=0?" to "+Names[x.Target]:"")+" ["+x.Kind+"]: "+x.Text));
  return "Day "+Round+". You speak as seat "+actor+" ("+Names[actor]+"). Living seats: "+seats+". Your current mood is "+Mood(actor)+". Let that affect your tone. Your tentative suspicion is seat "+top+"; this is an opinion, not evidence.\n"+(string.IsNullOrEmpty(playerMessage)?"Respond to a specific point from the public table.":"The human just addressed you. Answer this message naturally: "+playerMessage)+"\nRecent PUBLIC table messages only:\n"+recent;
 }
 public bool ApplySpoken(int who,string move,string text,string basis=null){
  if(Stage!=Phase.Day||who<1||!Living(who)||string.IsNullOrWhiteSpace(text)||text.Length>142||Repeat(who,text,false))return false;
  var p=(move??"").Split('|');
  if(p.Length==2&&int.TryParse(p[1],out int target)&&(p[0]=="SUSPECT"||p[0]=="DEFEND")&&Living(target)&&target!=who){
   Trace?.Agent(who,"decision_chat",p[0]+" "+Names[target]+". "+CheckBasis(who,target,basis)); return Move(who,p[0],target,true,text);
  }
  Trace?.Agent(who,"decision_chat","Spoke without changing position. "+CheckBasis(who,0,basis));Add(who,0,"REPLY",text,true);DecisionCount++;return true;
 }

 public void Script(int who){
  if(Stage!=Phase.Day||who<1||!Living(who))return;
  int known=Enumerable.Range(0,6).FirstOrDefault(x=>Living(x)&&evidence[who,x]==1);
  if(Living(known)&&evidence[who,known]==1){Trace?.Agent(who,"decision_chat","Raised suspicion from my own seer check.");Move(who,"SUSPECT",known,false);return;}
  var available=Enumerable.Range(0,6).Where(i=>Living(i)&&i!=who).ToArray();
  if(available.Length==0)return;
  int p=available.OrderByDescending(i=>Suspicion(who,i)).First();
  int q=available.Where(i=>evidence[who,i]==-1).DefaultIfEmpty(p).First();
  bool protect=roles[who]!=Role.Wolf&&q!=p; if(!protect&&rng.NextDouble()<.21){q=available.OrderBy(i=>doubt[who,i]).First();protect=true;} Trace?.Agent(who,"decision_chat",protect?"Defended the lowest-doubt candidate.":"Raised the leading suspicion from my own memory and public moves."); Move(who,protect?"DEFEND":"SUSPECT",protect?q:p,false);
 }
 public string PrivateView(int actor){
  if(actor<1||!Living(actor)||(Stage!=Phase.Day&&Stage!=Phase.Ballot))throw new InvalidOperationException("Wrong actor or phase.");
  var publicSeats=string.Join(", ",Enumerable.Range(0,6).Where(Living).Select(i=>i+"="+Names[i]));
  var publicLines=string.Join("; ",feed.Skip(Math.Max(0,feed.Count-9)).Select(x=>x.Actor<0?x.Text:Names[x.Actor]+" "+x.Kind+(x.Target>=0?" "+Names[x.Target]:"")));
  var own=string.Join(", ",Enumerable.Range(0,6).Where(i=>evidence[actor,i]!=0&&Living(i)).Select(i=>i+"="+(evidence[actor,i]==1?"wolf":"not wolf")));
  var beliefs=string.Join(", ",Enumerable.Range(0,6).Where(i=>i!=actor&&Living(i)).Select(i=>i+":"+doubt[actor,i].ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)));
  var ballots=string.Join(", ",Enumerable.Range(0,6).Where(i=>Living(i)&&votes[i]>=0).Select(i=>i+">"+votes[i]));
  return "Day "+Round+" "+Stage+". You are seat "+actor+" "+Names[actor]+". Your role: "+roles[actor]+". Your own checks: "+(own==""?"none":own)+". Your doubts (higher=suspicious): "+beliefs+". Living seats: "+publicSeats+". Public votes (voter>target): "+ballots+". Recent public events: "+publicLines+". Choose a living seat other than yourself. Wolves try to mislead. Village should question weak accusations. Change your mind if there is a good reason. Never reveal your own role.";
 }
 float Suspicion(int actor,int subject)=>Score(actor,subject,out _);
 float Score(int actor,int subject,out string reason){
  reason="not a legal target";
  if(subject==actor||!Living(subject))return -10000;
  if(evidence[actor,subject]==1){reason="my own seer check confirmed wolf";return 100;}
  if(evidence[actor,subject]==-1){reason="my own seer check cleared them";return -100;}
  float variation=(float)rng.NextDouble()*3.3f, memory=doubt[actor,subject]*1.4f;
  float prior=lastVotes[subject]==actor?1.4f:0f, heat=stanceTo[subject]==actor&&stances[subject]==1?2.1f+pressure[actor]*.36f:0f;
  float talk=0f;for(int i=0;i<6;i++)if(i!=actor&&Living(i)&&stanceTo[i]==subject)talk+=stances[i]*(i==0?.9f:.32f);
  float own=stanceTo[actor]==subject?stances[actor]*1.9f:0f;
  float crowd=Stage==Phase.Ballot&&Count(subject)>=2?(roles[actor]==Role.Wolf?.55f:-1.15f*caution[actor]):0f;
  reason=FormattableString.Invariant($"memory {memory:+0.0;-0.0;0}, prior vote {prior:0.0}, accusation pressure {heat:0.0}, public talk {talk:+0.0;-0.0;0}, own stance {own:+0.0;-0.0;0}, crowd {crowd:+0.0;-0.0;0}, variation {variation:0.0}");
  return variation+memory+prior+heat+talk+own+crowd;
 }
 int Choose(int a){
  var ranked=Enumerable.Range(0,6).Where(j=>Living(j)&&j!=a).Select(j=>{float score=Score(a,j,out string why);return new {j,score,why};}).OrderByDescending(x=>x.score).ToArray();
  if(ranked.Length==0)return -1;
  var f=ranked[0];
  string alt=ranked.Length>1?FormattableString.Invariant($"; runner-up {Names[ranked[1].j]} {ranked[1].score:0.0}"):"";
  Trace?.Agent(a,"decision_vote",FormattableString.Invariant($"Vote {Names[f.j]} {f.score:0.0} ({f.why}){alt}."));
  return f.j;
 }

 public bool BeginBallot(){
  if(Stage!=Phase.Day)return false;Stage=Phase.Ballot;voteCursor=0;
  for(int i=0;i<6;i++){votes[i]=-2;ballotReads[i]=0;}
  var o=Enumerable.Range(1,5).OrderBy(i=>rng.Next()).ToArray();o.CopyTo(order,0);
  Add(-1,-1,"BALLOT","The ballot is open. You can change your vote until it locks.");
  return true;
 }
 public bool CastPlayer(int target){
  if(Stage!=Phase.Ballot||!Living(0)||target!=-1&&(!Living(target)||target==0))return false;
  votes[0]=target;Nudge(target,.28f);Add(0,target,"VOTE",target<0?"I'm abstaining.":"I cast my ballot.");
  if(target>=0)for(int a=1;a<6;a++)if(Living(a)&&a!=target&&ballotReads[a]++==0)doubt[a,target]=Clamp(doubt[a,target]+.15f*caution[a]);
  return true;
 }
 public void RevealVotes(float fraction){
  if(Stage!=Phase.Ballot)return;
  int should=Math.Min(5,Math.Max(0,(int)Math.Floor(fraction*6)));
  while(voteCursor<should){
   int a=order[voteCursor++];if(!Living(a))continue;
   votes[a]=Choose(a);Nudge(votes[a],.39f);Trace?.Agent(a,"vote","Ballot to "+votes[a]+" based on my observations and checks.");
   Add(a,votes[a],"VOTE","I cast my ballot.");
  }
 }
 public bool FinishBallot(){
  if(Stage!=Phase.Ballot)return false;
  RevealVotes(1);
  int[] totals=new int[6];for(int i=0;i<6;i++){lastVotes[i]=votes[i]<0?-1:votes[i];if(lastVotes[i]>=0)totals[lastVotes[i]]++;}
  return Tally(totals);
 }
 public bool Vote(int target){
  if(Stage!=Phase.Day||Living(0)&&target!=-1&&(!Living(target)||target==0)||!Living(0)&&target!=-1)return false;
  BeginBallot();if(Living(0))CastPlayer(target);return FinishBallot();
 }
 bool Tally(int[] totals){
  int top=totals.Max();var topSeats=Enumerable.Range(0,6).Where(i=>totals[i]==top).ToArray();
  Tied=topSeats.Length>1;Eliminated=Tied||top==0?-1:topSeats[0];
  if(Eliminated>=0)alive[Eliminated]=false;
  ResultText=Eliminated<0?"The vote split. Nobody leaves the lodge.":Names[Eliminated]+" was voted out. Role: "+roles[Eliminated]+".";
  Add(-1,Eliminated,"VOTE",ResultText);
  Stage=Phase.VoteResult;CheckWin();return true;
 }
 public bool OpenNight(){
  if(Stage!=Phase.VoteResult)return false;
  Stage=Phase.Night;return true;
 }
 public bool ValidNightTarget(int seat){
  if(Stage!=Phase.Night||!Living(0)||!Living(seat))return false;
  switch(roles[0]){case Role.Wolf:case Role.Seer:return seat!=0;case Role.Doctor:return true;default:return false;}
 }
 public bool ResolveNight(int target){
  if(Stage!=Phase.Night||target!=-1&&!ValidNightTarget(target))return false;
  int wolf=LivingRole(Role.Wolf),seer=LivingRole(Role.Seer),doctor=LivingRole(Role.Doctor);
  int attack=PickNight(wolf,target,false), shield=PickNight(doctor,target,true), check=PickNight(seer,target,false);
  return NightResult(attack,shield,check,seer);
 }
 int LivingRole(Role role)=>Enumerable.Range(0,6).Where(i=>Living(i)&&roles[i]==role).DefaultIfEmpty(-1).First();
 int PickNight(int actor,int playerTarget,bool self){
  if(actor<0)return -1;if(actor==0)return playerTarget;
  return Enumerable.Range(0,6).Where(i=>Living(i)&&(self||actor!=i)).Select(i=>new {i,score=(roles[actor]==Role.Seer&&evidence[actor,i]!=0?-6:0)+rng.NextDouble()+(lastVotes[i]==actor&&roles[actor]==Role.Wolf?.8:0)}).OrderByDescending(x=>x.score).Select(x=>x.i).DefaultIfEmpty(-1).First();
 }
 internal bool NightResult(int attack,int shield,int check,int seer){
  if(Stage!=Phase.Night)return false;
  if(Living(seer)&&Living(check)&&seer!=check){evidence[seer,check]=roles[check]==Role.Wolf?1:-1;if(seer>0)Trace?.Agent(seer,"private_check","Seat "+check+(evidence[seer,check]==1?" is a wolf":" is not a wolf"));}
  if(LivingRole(Role.Wolf)>0)Trace?.Agent(LivingRole(Role.Wolf),"decision_night","Hunt seat "+attack);
  if(LivingRole(Role.Doctor)>0)Trace?.Agent(LivingRole(Role.Doctor),"decision_night","Protect seat "+shield);
  NightVictim=Living(attack)&&attack!=shield?attack:-1;
  if(NightVictim>=0)alive[NightVictim]=false;
  if(CheckWin())return true;
  if(Round>=8){Result=Winner.Draw;Stage=Phase.End;ResultText="The rescue crew arrived before either team could win.";return true;}
  Round++;BeginDay();return true;
 }
 bool CheckWin(){
  int wolves=Enumerable.Range(0,6).Count(i=>Living(i)&&roles[i]==Role.Wolf);
  if(wolves==0)Result=Winner.Village;else if(wolves>=AliveCount-wolves)Result=Winner.Wolves;else return false;
  Trace?.Main("end",Result.ToString());Stage=Phase.End;ResultText=Result==Winner.Village?"The village found the wolf.":"The wolves took control of the lodge.";return true;
 }
}