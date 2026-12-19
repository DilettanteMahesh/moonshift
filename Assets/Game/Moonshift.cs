using UnityEngine;
using System;
using System.Collections;
using System.Linq;
using System.IO;

public sealed class Moonshift : MonoBehaviour {
 static readonly Color BG=new Color32(13,20,28,255), Panel=new Color32(22,33,46,255), Tile=new Color32(31,46,60,255), LineColor=new Color32(47,65,82,255), Cream=new Color32(240,237,219,255), Dim=new Color32(162,179,184,255), Mint=new Color32(119,230,194,255), Gold=new Color32(235,185,109,255), Rose=new Color32(249,132,135,255);
 static readonly Color[] Tints={Mint,Gold,new Color32(113,201,237,255),Rose,new Color32(174,152,246,255),new Color32(152,193,145,255)};
 MoonMatch game; MoonDirector director;
 bool local=true,busy,asked,playerUsed,smoke,aiSmoke;
 string aiStatus="LOCAL AI READY",tip="";
 int pick=-1,gen,turnCursor,logSeat,queuedSeat=-1;
 string draft="",queued="";bool usedGrace,whisper,queuedWhisper,onlyReasons=true;
 readonly Vector2[] scroll=new Vector2[6]; readonly float[] previousBottom=new float[6];
 float stopsAt,talkAt,nextAi,logAt; bool logs; int[] talkOrder=new int[0]; string[] logLines=new string[0];
 float Left=>Mathf.Max(0,stopsAt-Time.unscaledTime);
 static readonly string[] LogFiles={"orchestrator.log","01-Jules.log","02-Mina.log","03-Cal.log","04-Inez.log","05-Sol.log"};
 GUIStyle giant,head,body,meta,caption,action,wrap,avatar;
 Texture2D backdrop;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){new GameObject("Moonshift").AddComponent<Moonshift>();}
 void Start(){
  director=gameObject.AddComponent<MoonDirector>(); if(!director.Configured){local=false; Debug.LogWarning(director.ConfigError);}
  var args=Environment.GetCommandLineArgs();
  smoke=args.Contains("-moon-smoke");aiSmoke=args.Contains("-moon-ai-smoke");
  Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
  if(smoke||aiSmoke){StartCoroutine(Verify());return;}
  Screen.SetResolution(1280,800,FullScreenMode.Windowed);
  BuildBackground();
 }
 void Update(){
  if(smoke||aiSmoke)return;
  if(game==null&&Input.GetKeyDown(KeyCode.Return)) StartMatch(true);
  if(Input.GetKeyDown(KeyCode.Escape)){if(logs){logs=false;return;}if(game==null)Application.Quit();else{gen++;game=null;}return;}
  if(game==null)return;
  switch(game.Stage){
  case MoonMatch.Phase.Day:
   if(Left<=0){Cast(-1);break;}
   if(!busy&&queuedSeat>0){int to=queuedSeat;var msg=queued;queuedSeat=-1;queued="";if(game.Living(to))StartCoroutine(RunConversation(game,to,gen,msg,queuedWhisper));}
   if(Time.unscaledTime>=talkAt){
    talkAt=Time.unscaledTime+9f;
    var live=talkOrder.Where(game.Living).ToArray();
    if(live.Length>0){int actor=live[turnCursor++%live.Length];if(local&&!busy&&Time.unscaledTime>=nextAi&&Left>8){nextAi=Time.unscaledTime+8;Ask(actor,false);}else if(!local)game.Script(actor);}
   }
   break;
  case MoonMatch.Phase.Ballot: game.RevealVotes(1-Left/15f);if(Left<=0)LockVoting();break;
  case MoonMatch.Phase.VoteResult: if(Left<=0)EnterNight();break;
  case MoonMatch.Phase.Night: if(Left<=0)Dawn(-1);break;
  }
  if(logs&&Time.unscaledTime>=logAt){logAt=Time.unscaledTime+.7f;RefreshLogs();}
 }
 void StartMatch(bool starter){
  game=new MoonMatch(Guid.NewGuid().GetHashCode(),starter,null,true);
  gen++;logs=false;whisper=false;pick=-1;tip="";Array.Clear(scroll,0,6);Array.Clear(previousBottom,0,6);
  StartDay();
 }
 void StartDay(){
  asked=false;playerUsed=false;turnCursor=0;stopsAt=Time.unscaledTime+82;talkAt=Time.unscaledTime+4;nextAi=Time.unscaledTime+1;queuedSeat=-1;queued=draft="";usedGrace=false;
  talkOrder=Enumerable.Range(1,5).OrderBy(i=>Guid.NewGuid()).ToArray();
  aiStatus=local?"LOCAL AI READY":"RULES ONLY";

 }
 void Auto(){
  if(busy||!local||game==null||game.Stage!=MoonMatch.Phase.Day)return;
  var a=Enumerable.Range(1,5).Where(game.Living).ToArray();
  if(a.Length>0)Ask(a[UnityEngine.Random.Range(0,a.Length)],false);
 }
 void Ask(int seat,bool manual){
  if(game==null||game.Stage!=MoonMatch.Phase.Day||!game.Living(seat)||seat==0)return;
  if(manual&&asked)return;
  if(local&&busy)return;
  if(manual)asked=true;
  if(!local){game.Script(seat);return;}
  StartCoroutine(RunConversation(game,seat,gen,""));
 }
 void SendSpeech(){
  if(game==null||game.Stage!=MoonMatch.Phase.Day||!game.Living(0)||string.IsNullOrWhiteSpace(draft))return;
  if(local&&queuedSeat>0){tip="One question is already queued. Give them a moment.";return;}
  int to=pick>0&&game.Living(pick)?pick:whisper?-1:talkOrder.FirstOrDefault(game.Living);
  if(to<=0)return;
  string line=draft.Trim();
  bool pm=whisper;
  if(pm?!game.PlayerWhispers(to,line):!game.PlayerSays(to,line))return;
  draft="";pick=to;
  if(!local){tip="Rules mode: local replies are off.";if(!pm)game.Script(to);return;}
  if(!usedGrace&&Left<16){stopsAt=Time.unscaledTime+16;usedGrace=true;}
  if(busy){queuedSeat=to;queued=line;queuedWhisper=pm;tip="Question queued for "+MoonMatch.Names[to]+".";}
  else {tip="You asked "+MoonMatch.Names[to]+".";StartCoroutine(RunConversation(game,to,gen,line,pm));}
 }
 IEnumerator RunConversation(MoonMatch match,int seat,int generation,string message,bool pm=false){
  busy=true;aiStatus=MoonMatch.Names[seat].ToUpperInvariant()+" IS THINKING";
  match.Trace?.Main("consult","Requesting a local spoken turn for seat "+seat+(message!=""?" in response to player":" during table discussion")+".");
  match.Trace?.Agent(seat,"consult","Used public conversation plus one bounded inclination from my own memory.");
  MoonDirector.Dialogue response=null;
  yield return director.Converse(pm?match.WhisperView(seat,message):match.DialogueView(seat,message),answer=>response=answer);
  busy=false;
  if(game!=match||generation!=gen||match.Stage!=MoonMatch.Phase.Day){match.Trace?.Main("late","Ignored a stale reply from seat "+seat);aiStatus=local?"LOCAL AI READY":"RULES ONLY";yield break;}
  if(response!=null&&(pm?match.ApplyWhisper(seat,response.move,response.line,response.basis):match.ApplySpoken(seat,response.move,response.line,response.basis))){
   aiStatus="LOCAL AI REPLY";
   if(message!="")tip=MoonMatch.Names[seat]+" replied. You can follow up.";
   Debug.Log("MOONSHIFT LIVE CHAT: Accepted local generated reply.");
  }else{
   if(!pm&&message=="")match.Script(seat);match.Trace?.Agent(seat,"fallback","No fresh valid model reply before the local deadline.");
   aiStatus="RULES FALLBACK";if(message!="")tip="No local reply arrived. The match continues.";
  }
 }
 void BuildBackground(){
  backdrop=new Texture2D(640,400,TextureFormat.RGB24,false);var px=new Color[640*400];
  for(int y=0;y<400;y++)for(int x=0;x<640;x++){
   var p=new Vector2(x,y);float moon=(p-new Vector2(479,284)).magnitude;
   Color c=Color.Lerp(BG,new Color32(37,62,81,255),Mathf.Clamp01(y/400f)*.75f+Mathf.Max(0,1-moon/175)*.13f);
   if(moon<42)c=Color.Lerp(c,new Color32(233,208,158,255),Mathf.Clamp01(42-moon));
   float ridge=82+Mathf.Sin(x*.021f)*20+Mathf.Cos(x*.039f+1)*15+Mathf.Sin(x*.011f+2)*28;
   if(y<ridge)c=Color.Lerp(BG,new Color32(33,49,60,255),.68f);
   float fore=49+Mathf.Sin(x*.018f+1)*23+Mathf.Cos(x*.046f)*9;
   if(y<fore)c=BG;
   uint key=(uint)(x*73856093)^((uint)y*19349663u);
   if(y>185&&moon>48&&key%1801==0)c=Color.Lerp(c,Cream,.57f);
   px[y*640+x]=c;
  }
  backdrop.SetPixels(px);backdrop.Apply(false,true);
 }
 GUIStyle Font(int s,Color c,FontStyle weight=FontStyle.Normal,TextAnchor align=TextAnchor.MiddleLeft,bool wrapLines=false){
  var f=new GUIStyle(GUI.skin.label){fontSize=s,fontStyle=weight,alignment=align,wordWrap=wrapLines,richText=false,clipping=TextClipping.Clip};
  f.normal.textColor=c;return f;
 }
 void Setup(){
  giant=Font(79,Cream,FontStyle.Bold);head=Font(29,Cream,FontStyle.Bold);
  body=Font(19,Cream);meta=Font(14,Dim,FontStyle.Bold);
  caption=Font(16,Mint,FontStyle.Bold);action=Font(18,Cream,FontStyle.Bold,TextAnchor.MiddleCenter);
  wrap=Font(18,Cream,FontStyle.Normal,TextAnchor.UpperLeft,true);
  avatar=Font(34,Cream,FontStyle.Bold,TextAnchor.MiddleCenter);
 }
 void Fill(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
 void Text(float x,float y,float w,float h,string s,GUIStyle style){GUI.Label(new Rect(x,y,w,h),s,style);}
 bool Btn(float x,float y,float w,float h,string s,Color tone,bool enable=true){
  var r=new Rect(x,y,w,h);bool hover=r.Contains(Event.current.mousePosition);
  Fill(r,enable?Color.Lerp(tone,Tile,hover?.74f:.87f):Color.Lerp(Panel,BG,.27f));
  Fill(new Rect(x,y,w,2),enable?tone:LineColor);Text(x+6,y,w-12,h,s,enable?action:Font(17,Dim,FontStyle.Normal,TextAnchor.MiddleCenter));
  bool click=enable&&GUI.Button(r,GUIContent.none,GUIStyle.none);return click;
 }
 void OnGUI(){
  if(smoke||aiSmoke||backdrop==null)return;
  if(giant==null)Setup();
  float s=Mathf.Min(Screen.width/1280f,Screen.height/800f);
  var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*s)/2,(Screen.height-800*s)/2,0),Quaternion.identity,new Vector3(s,s,1));
  GUI.DrawTexture(new Rect(0,0,1280,800),backdrop);
  if(game==null)Lobby();else if(logs)LogBoard();else Board();
  GUI.matrix=old;
 }
 void Lobby(){
  Fill(new Rect(40,42,720,704),new Color(.046f,.078f,.11f,.94f));Fill(new Rect(40,42,720,3),Gold);
  Text(81,78,620,42,"S O C I A L   D E D U C T I O N   /   S O L O",caption);
  Text(78,145,640,106,"MOONSHIFT",giant);
  Text(83,253,600,50,"Six seats. One wolf. No way off the mountain.",head);
  Text(83,331,625,37,"Talk by day. Vote someone out. Survive the night.",body);
  Text(83,376,620,37,"Type questions. NPCs answer using local Qwen.",body);
  if(Btn(83,451,600,58,"FIRST SHIFT   /   Play as a villager",Mint))StartMatch(true);
  if(Btn(83,520,600,54,"SHUFFLE ROLES   /   You could be the wolf",Gold))StartMatch(false);
  if(Btn(83,594,398,47,director.Configured?director.ModelLabel+"  /  "+(local?"ON":"OFF"):"AI CONFIG INVALID",local?Mint:Dim,director.Configured))local=!local;
  if(Btn(494,594,189,47,"QUIT",Dim))Application.Quit();
  Text(83,660,620,35,director.Configured?"Rules mode needs no AI. Edit moonshift.config.json to change models.":"Fix moonshift.config.json, or play without AI.",meta);
 }
 void Board(){
  var phase=game.Stage;
  bool night=phase==MoonMatch.Phase.Night;
  bool day=phase==MoonMatch.Phase.Day;
  bool vote=phase==MoonMatch.Phase.Ballot;
  bool end=phase==MoonMatch.Phase.End;
  Color phaseColor=night?new Color32(180,161,250,255):end?Gold:Mint;
  Fill(new Rect(0,0,1280,800),new Color(.045f,.07f,.095f,.79f));
  Fill(new Rect(28,22,1224,99),Panel);Fill(new Rect(28,22,1224,3),phaseColor);
  Text(50,36,375,46,"MOONSHIFT",head);
  Text(51,82,580,28,(night?"NIGHT ":day?"DISCUSSION ":vote?"LIVE VOTE ":end?"FINAL RESULT  /  DAY ":"VOTE RESULTS  /  DAY ")+game.Round+"   /   "+game.AliveCount+" ALIVE",caption);
  if(!end){float length=day?82:vote?15:phase==MoonMatch.Phase.VoteResult?7:19;Text(504,36,128,42,Mathf.CeilToInt(Left).ToString("00")+" s",head);Fill(new Rect(504,87,112,5),BG);Fill(new Rect(504,87,112*Left/length,5),Left<6?Rose:phaseColor);}
  Fill(new Rect(648,43,333,50),Tile);
  Text(666,49,305,35,"YOUR ROLE: "+game.MyRole.ToString().ToUpperInvariant(),caption);
  if(Btn(997,44,111,46,"LOGS",Gold)){logs=true;RefreshLogs();return;}
  if(Btn(1120,44,107,46,"EXIT",Dim)){gen++;game=null;return;}
  for(int i=0;i<6;i++){
   bool alive=game.Living(i);float x=28+238*(i%3),y=146+189*(i/3);var r=new Rect(x,y,222,171);
   Color c=alive?Tints[i]:Dim;
   Fill(r,pick==i?Color.Lerp(Tile,c,.29f):alive?Tile:Panel);
   Fill(new Rect(x,y,222,pick==i?4:2),c);
   Fill(new Rect(x+14,y+24,52,52),Color.Lerp(Panel,c,alive?.22f:.08f));
   Text(x+14,y+24,52,52,MoonMatch.Names[i].Substring(0,1),avatar);
   Text(x+77,y+21,132,33,MoonMatch.Names[i],head);
   string tally=vote?game.Count(i)+" VOTES":i==0?"YOUR SEAT":alive?game.Mood(i).ToUpperInvariant():"ELIMINATED";
   Text(x+78,y+55,128,24,tally,vote?caption:alive&&game.Mood(i)=="Rattled"?Font(14,Rose,FontStyle.Bold):alive&&game.Mood(i)=="Suspicious"?Font(14,Gold,FontStyle.Bold):meta);
   var mark=game.KnownRole(i)?game.ShownRole(i).ToString().ToUpperInvariant():"ROLE HIDDEN";
   if(game.MyRole==MoonMatch.Role.Seer&&game.PrivateCheck(i)!=0&&alive&&!end)mark=game.PrivateCheck(i)>0?"YOUR CHECK: WOLF":"YOUR CHECK: NOT WOLF";
   Text(x+14,y+87,201,29,mark,alive?caption:meta);
   var last=game.LastVote(i);
   if(vote){
    int v=game.LiveVote(i);string who=game.Voters(i);
    Text(x+14,y+112,200,24,who==""?"No votes for this seat":who,Font(14,game.Count(i)>1?Gold:Dim));
    Text(x+14,y+139,200,21,!alive?"OUT":v>=0?"VOTE -> "+MoonMatch.Names[v].ToUpperInvariant():v==-1?"ABSTAINED":"VOTE PENDING",meta);
   } else {
    string foot=!alive?"OUT OF THE MATCH":!day&&last>=0?"LAST VOTE: "+MoonMatch.Names[last].ToUpperInvariant():pick==i?"SELECTED":"";
    Text(x+14,y+128,200,22,foot,meta);
   }
   if((whisper&&i>0||!end&&((day||vote)&&alive&&i!=0||night&&game.ValidNightTarget(i)))&&GUI.Button(r,GUIContent.none,GUIStyle.none)){if(whisper&&pick!=i)draft="";pick=i;tip="";if(vote&&!whisper&&game.Living(0))game.CastPlayer(i);}
  }
  Fill(new Rect(742,146,510,551),Panel);Fill(new Rect(742,146,510,2),phaseColor);
  Text(761,157,235,42,whisper?"Whisper":"At the table",head);
  if(Btn(995,157,106,39,"TABLE",whisper?Dim:Mint)){whisper=false;draft="";}
  if(Btn(1111,157,119,39,"WHISPER",whisper?Gold:Dim)){whisper=true;draft="";}
  int channel=whisper&&pick>0?pick:0;
  Text(761,202,353,27,whisper?(channel>0?"ONLY YOU AND "+MoonMatch.Names[channel].ToUpperInvariant():"SELECT A PLAYER CARD"):(local?aiStatus:"RULES MODE"),meta);
  bool latest=Btn(1120,200,111,31,"LATEST",Dim);
  if(!whisper||channel>0)Transcript(whisper?game.WhisperFeed(channel):game.Feed,channel,latest);
  else Text(769,285,439,61,"Select an NPC on the left to open your private conversation.",wrap);
  Fill(new Rect(28,528,698,169),Panel);
  if(end){
   Text(46,540,664,42,game.Result==MoonMatch.Winner.Draw?"DRAW":game.MyTeamWon?"YOUR TEAM WINS":"YOUR TEAM LOSES",head);
   Text(46,581,664,34,game.ResultText,body);
   if(Btn(46,634,305,45,"PLAY AGAIN  /  SHUFFLE",Mint)){StartMatch(false);return;}
   Text(372,641,325,32,"Local moves accepted: "+game.DecisionCount,meta);
  } else if(day){
   bool valid=pick>0&&game.Living(pick);
   Text(46,540,662,35,game.Living(0)?valid?"Selected: "+MoonMatch.Names[pick]:"Select a player card to talk or vote.":"You're out. Watch the remaining votes.",head);
   if(Btn(46,587,200,42,"ASK THEIR TAKE",Mint,valid&&!asked&&!busy&&game.Living(0)))Ask(pick,true);
   bool nudge=valid&&game.Living(0)&&!playerUsed;
   if(Btn(257,587,178,42,"SUSPECT",Rose,nudge)){game.MakePublic(pick,false);playerUsed=true;}
   if(Btn(446,587,178,42,"DEFEND",Gold,nudge)){game.MakePublic(pick,true);playerUsed=true;}
   if(Btn(46,642,245,42,"DEFEND YOURSELF",Gold,game.CanDefend))OwnDefense(false);
   if(Btn(301,642,176,42,"CHALLENGE",Gold,game.CanDefend))OwnDefense(true);
   if(Btn(487,642,217,42,"OPEN VOTING",Dim))Cast(-1);
  } else if(vote){
   Text(46,539,663,38,game.Living(0)?"Click a card to vote. Click again to switch.":"Watch the live ballots",head);
   Text(46,584,647,30,game.Count(0)>0?game.Voters(0)+" voted for you.":"Ballots appear as people commit. Ties remove nobody.",body);
   if(Btn(46,632,222,48,"DEFEND YOURSELF",Gold,game.CanDefend))OwnDefense(false);
   if(Btn(280,632,178,48,"CHALLENGE",Gold,game.CanDefend))OwnDefense(true);
   if(Btn(470,632,234,48,"ABSTAIN",Dim,game.Living(0)))game.CastPlayer(-1);
  } else if(night){
   string power=game.MyRole==MoonMatch.Role.Seer?"INSPECT":game.MyRole==MoonMatch.Role.Doctor?"PROTECT":"HUNT";
   bool active=game.Living(0)&&game.MyRole!=MoonMatch.Role.Villager;
   Text(46,540,661,39,active?power+" a player tonight":"The lodge sleeps",head);
   Text(46,586,671,31,active?(game.ValidNightTarget(pick)?"Selected: "+MoonMatch.Names[pick]:"Click a living player card."):"You don't have a night action.",body);
   if(Btn(46,642,340,42,active?power+" SELECTED PLAYER":"CONTINUE TO DAWN",phaseColor,!active||game.ValidNightTarget(pick)))Dawn(active?pick:-1);
   if(active&&Btn(396,642,228,42,"SKIP NIGHT ACTION",Dim))Dawn(-1);
  } else {
   Text(46,543,663,39,"Votes counted",head);
   Text(46,590,666,31,game.ResultText,body);
   if(Btn(46,642,341,42,"BEGIN NIGHT",phaseColor))EnterNight();
  }
  Fill(new Rect(28,716,1224,58),Panel);
  if(day&&game.Living(0))ChatBar();
  else Text(49,727,1150,34,tip!=""?tip:end?"All roles are now revealed on the cards.":night?"Wolf hunts. Doctor protects. Seer inspects.":"A tied vote eliminates nobody. Wolves win at parity.",meta);
 }
 void Transcript(System.Collections.Generic.IReadOnlyList<MoonMatch.Line> lines,int channel,bool latest){
  var view=new Rect(761,240,473,431); const float width=445;
  float height=8;
  for(int i=0;i<lines.Count;i++) height+=Mathf.Max(36,wrap.CalcHeight(new GUIContent(lines[i].Text),width-14))+41;
  float bottom=Mathf.Max(0,height-view.height);
  if(latest||scroll[channel].y>=previousBottom[channel]-22)scroll[channel].y=bottom;
  previousBottom[channel]=bottom;
  scroll[channel]=GUI.BeginScrollView(view,scroll[channel],new Rect(0,0,width,height),false,true);
  float y=4;
  for(int i=0;i<lines.Count;i++){
   var e=lines[i];float h=Mathf.Max(36,wrap.CalcHeight(new GUIContent(e.Text),width-14))+41;
   if(y+h>=scroll[channel].y&&y<=scroll[channel].y+view.height){
    if(i==lines.Count-1)Fill(new Rect(1,y,width-3,h-5),Color.Lerp(Tile,e.Actor<0?Mint:Tints[e.Actor],.08f));
    Fill(new Rect(2,y+1,2,h-8),e.Actor<0?LineColor:Tints[e.Actor]);
    string tag="D"+e.Day+"  /  "+(e.Actor<0?"TABLE":MoonMatch.Names[e.Actor])+(e.Actor<0||e.Kind=="VOTE"||e.Kind=="SWITCH"?"  /  "+e.Kind:"")+(e.Target>=0?" "+MoonMatch.Names[e.Target]:"")+(e.Local?"  [LOCAL AI]":"");
    Text(10,y+3,width-18,25,tag,e.Local?caption:meta);
    Text(8,y+32,width-14,h-35,e.Text,wrap);
   }
   y+=h;
  }
  if(lines.Count==0)Text(8,13,width-14,64,"No whispers here yet. Type below to start.",wrap);
  GUI.EndScrollView();
 }
 void ChatBar(){
  string recipient=pick>0&&game.Living(pick)?MoonMatch.Names[pick]:"a player";
  Text(48,721,248,22,(whisper?"WHISPER TO ":"AT THE TABLE: ")+recipient.ToUpperInvariant(),caption);
  Text(48,743,250,22,queuedSeat>0?"REPLY QUEUED":busy?"LOCAL MODEL THINKING":"TYPE YOUR OWN LINE",meta);
  var st=new GUIStyle(GUI.skin.textField){fontSize=18,padding=new RectOffset(11,11,8,5),richText=false};
  GUI.SetNextControlName("moon-chat");
  bool enter=Event.current.type==EventType.KeyDown&&(Event.current.keyCode==KeyCode.Return||Event.current.keyCode==KeyCode.KeypadEnter)&&GUI.GetNameOfFocusedControl()=="moon-chat";
  draft=GUI.TextField(new Rect(288,727,775,39),draft,148,st);
  if(enter){Event.current.Use();SendSpeech();}
  if(Btn(1077,727,150,39,whisper?"WHISPER":"SEND",whisper?Gold:Mint,draft.Trim().Length>0&&queuedSeat<1&&(!whisper||pick>0)))SendSpeech();
 }
 void OwnDefense(bool challenge){
  if(!game.DefendMe(challenge)){tip="Nobody has accused you directly yet.";return;}
  tip=game.Deflected>0?game.Deflected+" ballot(s) moved after you defended yourself.":"They heard you. Each player weighs your defense separately.";
 }
 void Cast(int target){
  if(!game.BeginBallot())return;
  stopsAt=Time.unscaledTime+15;pick=-1;queuedSeat=-1;queued=draft="";tip="Click a seat to vote. You can change it until the timer ends.";
 }
 void LockVoting(){
  if(!game.FinishBallot())return;
  gen++;pick=-1;tip="Final votes are shown on each card.";stopsAt=Time.unscaledTime+7;
 }
 void EnterNight(){
  if(!game.OpenNight())return;
  pick=-1;tip="Choose a target before dawn if you have a night power.";stopsAt=Time.unscaledTime+19;
 }
 void Dawn(int target){
  if(!game.ResolveNight(target))return;
  gen++;pick=-1;asked=false;playerUsed=false;tip=game.NightVictim>=0?MoonMatch.Names[game.NightVictim]+" was eliminated overnight.":"Everybody survived the night.";
  if(game.Stage==MoonMatch.Phase.Day)StartDay();
 }
 void RefreshLogs(){
  if(game?.Trace==null){logLines=new[]{"Logging is unavailable for this match."};return;}
  try{
   var file=Path.Combine(game.Trace.Folder,LogFiles[logSeat]);
   if(!File.Exists(file)){logLines=new[]{"No events for this seat yet."};return;}
   var all=File.ReadAllLines(file);if(onlyReasons&&logSeat>0)all=all.Where(x=>x.Contains("| decision_")||x.Contains("| private_check")||x.Contains("| mood")||x.Contains("| role")).ToArray();logLines=all.Skip(Math.Max(0,all.Length-15)).Reverse().ToArray();
  }catch(IOException){logLines=new[]{"Log temporarily unavailable."};}catch(UnauthorizedAccessException){logLines=new[]{"Log access unavailable."};}
 }
 void LogBoard(){
  Fill(new Rect(20,19,1240,762),Panel);Fill(new Rect(20,19,1240,3),Gold);
  Text(46,39,920,58,"LIVE MATCH LOGS",head);
  Text(48,97,1100,28,"Spoilers: individual logs include private roles. Match clocks keep running.",meta);
  if(Btn(1068,47,163,47,"BACK TO MATCH",Mint)){logs=false;return;}
  for(int i=0;i<6;i++){
   var title=i==0?"ORCHESTRATOR":MoonMatch.Names[i].ToUpperInvariant();
   if(Btn(48+i*198,147,187,44,title,i==logSeat?Gold:Dim)){logSeat=i;RefreshLogs();}
  }
  Text(48,210,943,30,game.Trace?.Folder??"Local log path unavailable",caption);
  if(Btn(1011,204,214,37,onlyReasons?"DECISIONS ONLY":"ALL EVENTS",Gold)){onlyReasons=!onlyReasons;RefreshLogs();}
  for(int i=0;i<logLines.Length;i++){
   Fill(new Rect(47,248+i*30,1185,1),LineColor);
   Text(49,247+i*30,1175,29,logLines[i],Font(15,Cream));
  }
  Text(50,733,1170,30,"Showing newest 15 events. Full files are saved in the folder above.",meta);
 }
 IEnumerator Verify(){
  if(smoke){
   var alternate=MoonConfig.Parse("{\"model\":\"gemma3:4b\",\"port\":11444}");
   bool invalidPort=false,invalidModel=false,invalidPath=false;
   try{MoonConfig.Parse("{\"port\":65536}");}catch(FormatException){invalidPort=true;}
   try{MoonConfig.Parse("{\"model\":\"model:cloud\"}");}catch(FormatException){invalidModel=true;}
   try{MoonConfig.Parse("{\"model\":\"https://example.invalid/a\"}");}catch(FormatException){invalidPath=true;}
   bool allowLocal=MoonDirector.IsInstalled("{\"models\":[{\"name\":\"gemma3:4b\",\"size\":1000}]}","gemma3:4b");
   bool rejectRemote=!MoonDirector.IsInstalled("{\"models\":[{\"name\":\"gemma3:4b\",\"size\":1000,\"remote_host\":\"https://example.invalid\"}]}","gemma3:4b");
   if(alternate.model!="gemma3:4b"||alternate.Api("tags")!="http://127.0.0.1:11444/api/tags"||!invalidPort||!invalidModel||!invalidPath||!allowLocal||!rejectRemote){Debug.LogError("MOONSHIFT CONFIG FAIL");Application.Quit(14);yield break;}
   Debug.Log("MOONSHIFT CONFIG PASS: alternate model and port accepted; invalid ports, paths, and remote models rejected.");
   var full=new MoonMatch(160,true);
   for(int j=0;j<103;j++)full.PlayerSays(1,"Numbered public message "+j);
   full.PlayerWhispers(1,"Private smoke marker");
   bool leaked=full.Feed.Any(x=>x.Text.Contains("Private smoke marker"))||full.DialogueView(2,"").Contains("Private smoke marker")||full.WhisperFeed(2).Count!=0;
   if(leaked||!full.Feed.Any(x=>x.Text=="Numbered public message 0")){Debug.LogError("MOONSHIFT SMOKE transcript retention or isolation failed");Application.Quit(11);yield break;}
   Debug.Log("MOONSHIFT SMOKE PASS: preserved more than 100 lines, private whisper did not leak.");
   var moodFixture=new MoonMatch(401,true); for(int i=0;i<4;i++)moodFixture.MakePublic(1,false);
   if(moodFixture.Mood(1)=="Calm"){Debug.LogError("MOONSHIFT SMOKE: accusations did not change mood");Application.Quit(10);yield break;}
   Debug.Log("MOONSHIFT SMOKE PASS: repeated accusations increase visible NPC pressure.");
   bool village=false,wolves=false,draw=false,tie=false,checkedAlignment=false,protectedNight=false,split=false,deflected=false,checkedVotes=false;
   for(int i=0;i<340;i++){
    var m=new MoonMatch(i,false,(MoonMatch.Role)(i%4));
    if(m.Apply(1,"SUSPECT|1")||m.Apply(1,"SUSPECT|6")||m.Apply(1,"PICK|2")||m.Vote(0)){Debug.LogError("MOONSHIFT SMOKE invalid action accepted");Application.Quit(3);yield break;}
    for(int j=0;j<30&&m.Stage!=MoonMatch.Phase.End;j++){
     if(m.Stage==MoonMatch.Phase.Day){var t=Enumerable.Range(1,5).Where(m.Living).DefaultIfEmpty(-1).First();m.BeginBallot();m.RevealVotes(.45f);checkedVotes|=m.LivingBallots>0&&m.LivingBallots<m.AliveCount;if(m.Living(0)&&i%3!=0&&t>=0)m.CastPlayer(t);m.RevealVotes(.86f);split|=Enumerable.Range(0,6).Count(k=>m.Count(k)>0)>1;if(m.Count(0)>0){m.DefendMe();deflected|=m.Deflected>0;}m.FinishBallot();tie|=m.Tied;}
     else if(m.Stage==MoonMatch.Phase.VoteResult)m.OpenNight();
     else {
      var t=Enumerable.Range(0,6).Where(m.ValidNightTarget).DefaultIfEmpty(-1).First();
      m.ResolveNight(t);
      checkedAlignment|=m.MyRole==MoonMatch.Role.Seer&&t!=-1&&m.PrivateCheck(t)!=0;
      protectedNight|=m.NightVictim<0&&m.MyRole==MoonMatch.Role.Doctor&&t!=-1;
     }
    }
    if(m.Stage!=MoonMatch.Phase.End){Debug.LogError("MOONSHIFT SMOKE never ended");Application.Quit(4);yield break;}
    village|=m.Result==MoonMatch.Winner.Village;wolves|=m.Result==MoonMatch.Winner.Wolves;draw|=m.Result==MoonMatch.Winner.Draw;
   }
   if(!village||!wolves||!tie||!checkedAlignment||!protectedNight||!split||!deflected||!checkedVotes){Debug.LogError("MOONSHIFT SMOKE coverage missed");Application.Quit(5);yield break;}
   Debug.Log("MOONSHIFT SMOKE PASS: 340 native simulations, village and wolf wins, staggered split ballots, defenses changed votes, tied ballots, seer reads and protected nights. Draw seen: "+draw);
  }
  if(aiSmoke){
   game=new MoonMatch(19,true,null,true);
   const string input="Between us, is the silver whistle a better lead than Mina’s old vote? Pick one.";
   if(!game.PlayerWhispers(1,input)||game.Feed.Any(x=>x.Text.Contains("silver whistle"))||game.WhisperFeed(2).Count!=0||game.DialogueView(2,"").Contains("silver whistle")){Debug.LogError("MOONSHIFT CHAT FAIL: whisper isolation");Application.Quit(7);yield break;}
   Debug.Log("MOONSHIFT CHAT PASS: whisper absent from public feed and other NPC views.");
   Debug.Log("MOONSHIFT TRACE PATH: "+game.Trace.Folder);
   for(int i=0;i<2&&game.DecisionCount<1;i++){
    MoonDirector.Dialogue answer=null;yield return director.Converse(game.WhisperView(1,input),x=>answer=x);
    if(answer!=null&&game.ApplyWhisper(1,answer.move,answer.line,answer.basis)){
     Debug.Log("MOONSHIFT CHAT PASS: typed player input received a real local reply: "+answer.line);
    }
   }
   if(game.DecisionCount<1){Debug.LogError("MOONSHIFT CHAT FAIL: no local dialogue");Application.Quit(6);yield break;}
   if(game.Mood(1)==null){Application.Quit(9);yield break;}
   if(game.WhisperFeed(1).Count!=2||game.Feed.Any(x=>x.Local)){Debug.LogError("MOONSHIFT CHAT FAIL: private reply leaked");Application.Quit(12);yield break;}
   game.Vote(-1);
   if(game.Stage==MoonMatch.Phase.Day){Application.Quit(8);yield break;}
   Debug.Log("MOONSHIFT CHAT PASS: match proceeded to voting without dialogue controlling the referee.");
  }
  Application.Quit(0);
 }
}