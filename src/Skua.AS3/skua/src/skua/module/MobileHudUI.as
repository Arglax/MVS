package skua.module {
import flash.display.Bitmap;
import flash.display.BitmapData;
import flash.display.Stage;
import skua.Main;
import skua.util.SFSEvent;
import flash.display.DisplayObject;
import flash.display.DisplayObjectContainer;
import flash.display.MovieClip;
import flash.display.Graphics;
import flash.display.InteractiveObject;
import flash.display.Shape;
import flash.display.SimpleButton;
import flash.display.Sprite;
import flash.events.Event;
import flash.events.KeyboardEvent;
import flash.events.MouseEvent;
import flash.filters.DropShadowFilter;
import flash.filters.GlowFilter;
import flash.geom.ColorTransform;
import flash.geom.Matrix;
import flash.geom.Point;
import flash.geom.Rectangle;
import flash.text.TextField;
import flash.text.TextFieldAutoSize;
import flash.text.TextFormat;
import flash.utils.ByteArray;
import flash.utils.Dictionary;
import flash.utils.getQualifiedClassName;
public class MobileHudUI extends Module {
    private static const MH_POT_SCALE:Number = 1.25;
    private static const MH_POT_GAP:Number = 10;
    private static const MH_POT_TOUCH:Number = 4;
    private static const MH_GOLD_K:Number = 1.6;
    private static const MH_PRESET_EXTRA:Object = {
        "mvsImproveFps":true,
        "mvsJoystick":true
    };
    private static var mhPresetPending:String = null;
    private static const MH_ANGLE:Array = [0, 125, 180, 235, 290];
    private static const MH_DASH_ANGLE:Number = 50;
    private static const MH_GAP:Number = 12;
    private static const MH_STEPS:Array = [1.5, 1.25, 1, 0];
    private static const MH_STAGE_W:Number = 958;
    private static var mhOn:Boolean = false;
    private static var mhApplied:Boolean = false;
    private static var mhMobileClass:* = null;
    private static var mhBar:* = null;
    private static var mhBarX:Number = 0;
    private static var mhBarY:Number = 0;
    private static var mhSlot:Rectangle = null;
    private static var mhPitch:Number = 45;
    private static var mhSeen:Dictionary = new Dictionary(true);
    private static var mhScaled:Array = [];
    private static var mhHidden:Array = [];
    private static var mhMask:Shape = null;
    private static var mhMenu:* = null;
    private static var mhArea:* = null;
    private static var mhAreaY:Number = 0;
    private static var mhTray:* = null;
    private static var mhCluster:* = null;
    private static var mhClusterPos:Array = null;
    private static var mhClusterAt:int = 0;
    private static var mhPotDeg:Number = 0;
    private static var mhDashDeg:Number = 50;
    private static var mhBarVis:Boolean = true;
    private static var mhGold:* = null;
    private static var mhGoldM:Matrix = null;
    private static var mhHudTick:int = 0;
    private static var mhPort:* = null;
    private static var mhPortX:Number = 0;
    private static var mhPortY:Number = 0;
    private static var mhTarget:* = null;
    private static var mhTargetX:Number = 0;
    private static var mhTargetY:Number = 0;
    private static var mhTargetW:Number = 0;
    private static var mhBtnP:Sprite = null;
    private static var mhBtnT:Sprite = null;
    private static var mhDrawn:Dictionary = new Dictionary(true);
    public function MobileHudUI() {
        super("MobileHudUI");
    }
    public static function setMobileHud(on:Boolean):void {
        mhOn = on;
    }
    override public function onFrame(game:*):void {
        mhFrame(game);
    }
    private static const MH_OPTS:Array = [
        ["mvsImproveFps", "Improve FPS", "MVS: smoother, steadier frames: in-between pictures, a frame governor that lowers graphics only when that helps, and removed objects left still.\nOff runs the game the way plain Ruffle does."],
        ["mvsIcons", "Floating Icons", "MVS: the small floating MVS buttons over the game, such as the chat button.\nOff hides them; everything they open is still in the side rails."],
        ["mvsOptRows", "Big Option Rows", "MVS: every row in this Options window is twice as tall, with larger text and a larger switch, so a finger hits the right one.\nSearch and scrolling work as before."],
        ["mvsMobileLayout", "Mobile Layout", "MVS: lays out the game's mobile controls for phones while Mobile Controls is on.\nThe skill bar becomes your drops and potion, the skill buttons sit around auto attack, the portraits are larger, and the room's player count moves into the bar.\nOff gives the game's own layout."],
        ["mvsJoystick", "Dynamic Joystick", "MVS: the joystick appears wherever your thumb lands on the left 35% of the screen, not only near its corner, so a move never turns into a tap.\nA touch that doesn't move is still a tap. Needs Mobile Controls."],
        ["mvsLongDash", "Long Dash", "MVS: the mobile dash goes 3 times as far, like the classic dash across the screen.\nTakes effect the next time the game starts."],
        ["mvsPotionSlot", "Potion Beside Skills", "MVS (Mobile Layout): the potion button sits at the lower left of skill 1 with a gold ring; an empty socket shows there while no potion is equipped.\nOff: the potion stays in the bar."],
        ["mvsBigGold", "Big Gold", "MVS (Mobile Layout): the gold on the bottom bar is 1.6 times as big, centered on the bar."],
        ["mvsSkillLift", "Skills Lift", "MVS (Mobile Layout): the skill buttons move down to sit just above the bottom bar.\nOff: they stay where the game puts them."],
        ["mvsPortraits", "Big Portraits", "MVS (Mobile Layout): larger player and target portraits."],
        ["mvsSwipe", "Swipe Scrolling", "MVS: swipe lists, shops, quests and the chat with a finger."],
        ["mvsChatUi", "Mobile Chat", "MVS: larger chat text, and the chat entry bar stays hidden until you ask for it with the chat button (or Enter).\nSending (Enter) closes the bar again; the chat log always stays."],
        ["mvsAuras", "Improved Auras", "MVS: windows for your and your target's auras: stacks, timers, Decay and Enrage warnings, tap one for details."],
        ["mvsQuestUi", "Big Quest Window", "MVS: the quest log and the quest lists of NPCs open in a wide quest window: your quests on the left, and the chosen quest's text, required items, rewards and the Accept, Turn In and Abandon buttons on the right.\nTurn In shows how many times you can turn in at once. Off gives the game's own quest window."],
        ["mvsInvUI", "Inventory UI", "MVS: larger inventory rows and category icons; classes show their rank, gear its enhancement.\nReopen the bag to see the change."],
        ["mvsInvFilter", "Inventory Filter", "MVS: sort weapons, armor, helms and capes by a damage type or a boost (the Sort chip in the bag).\nReopen the bag to see the change."],
        ["mvsBagUi", "Big Bag Controls", "MVS: a taller item search bar in the bag and larger category tabs (All, Items, Class, Misc, House); about three fit across, drag them sideways for the rest."],
        ["mvsClassRating", "Class Rating", "MVS: star ratings for classes in the inventory.\nReopen the bag to see the change."],
        ["mvsDrops", "MVS Drops", "MVS: drops wait in the Drops panel and the bar instead of popping up over the game."],
        ["mvsAutoTurnIn", "Auto-Turn In", "MVS: turns in finished quests for you, as many as you can at once.\nAsks which reward you want. Off by default."]
    ];
    private static const MH_OPT_ONOFF:Object = {
        "mvsImproveFps": ["Smoother, steadier frames: in-between pictures, the frame governor, removed objects left still.", "Frames the way plain Ruffle draws them."],
        "mvsMobileLayout": ["Skill buttons around auto attack, drops and potion in the bar, bigger portraits.", "The game's own mobile layout."],
        "mvsPotionSlot": ["The potion button beside skill 1, with an empty socket when none is equipped.", "The potion stays in the bottom bar."],
        "mvsBigGold": ["Gold 1.6 times as big, centered on the bottom bar.", "The game's own gold size."],
        "mvsSkillLift": ["Skill buttons sit just above the bottom bar.", "Skill buttons stay where the game puts them."],
        "mvsPortraits": ["Larger player and target portraits.", "The game's own portrait size."],
        "mvsJoystick": ["Put your thumb down anywhere on the left 35% to steer.", "The game's normal joystick: only its fixed corner spot works."],
        "mvsLongDash": ["The dash goes 3 times as far (from the next game start).", "The game's normal short mobile dash."],
        "mvsSwipe": ["Drag lists, shops, quests and the chat with a finger.", "Use the scroll bars and arrows."],
        "mvsAuras": ["Aura windows for you and your target, with stacks and timers.", "Only the game's own aura icons."],
        "mvsInvUI": ["Bigger rows and icons; class ranks and enhancements shown.", "The game's normal inventory."],
        "mvsInvFilter": ["A Sort chip in the bag: by damage type or boost.", "The game's normal sorting."],
        "mvsClassRating": ["Star ratings on classes in the inventory and preview.", "No stars."],
        "mvsDrops": ["Drops collect in the Drops panel and the bar.", "Drops pop up over the game as usual."],
        "mvsAutoTurnIn": ["Finished quests turn in by themselves.", "You turn in quests yourself."],
        "mvsOptRows": ["Options rows twice as tall, larger text and switches.", "The normal Options rows."],
        "mvsBagUi": ["A taller search bar and larger, swipeable category tabs in the bag.", "The game's own search bar and tabs."],
        "mvsChatUi": ["Larger chat text; the entry bar shows when you tap the chat button.", "The game's own chat, always shown."],
        "mvsQuestUi": ["A wide quest window with a quest list, big text, rewards and colored Turn In and Abandon buttons.", "The game's own quest window."],
        "mvsIcons": ["The floating MVS buttons over the game.", "No floating buttons; use the side rails."]
    };
    private static const MH_DEFAULT_OFF:Object = {
        "mvsAutoTurnIn":true
    };
    private static const MVS_UI_KEYS:Object = {
        "mvsIcons":true,
        "mvsOptRows":true,
        "mvsMobileLayout":true,
        "mvsPotionSlot":true,
        "mvsBigGold":true,
        "mvsSkillLift":true,
        "mvsPortraits":true,
        "mvsSwipe":true,
        "mvsChatUi":true,
        "mvsAuras":true,
        "mvsQuestUi":true,
        "mvsInvUI":true,
        "mvsInvFilter":true,
        "mvsBagUi":true,
        "mvsClassRating":true,
        "mvsDrops":true
    };
    private static const MH_ROW_H:Number = 35;
    private static const MH_HEAD_H:Number = 26;
    private static const MH_ROW_K:Number = 2;
    private static const MH_HEAD_K:Number = 1.5;
    private static const MH_FONT_K:Number = 1.35;
    private static const MH_PILL_K:Number = 1.4;
    private static var mhBigOf:Dictionary = new Dictionary(true);
    private static var mhBigRow:Dictionary = new Dictionary(true);
    private static var mhOptHelpOf:Dictionary = new Dictionary(true);
    private static var mhOptMarked:Dictionary = new Dictionary(true);
    private static var mvsErrCount:int = 0;
    private static var mvsLastErr:String = "";
    private static var mvsNativeTick:int = 0;
    private static const CHAT_K:Number = 1.35;
    private static const CHAT_BAR_CLASSIC:Array = ["tebg","te","tt","bsend","bCannedChat"];
    private static const CHAT_BAR_NC:Array = ["ncTxtBG","ncHistory","ncSendText","ncPrefix","ncCannedChat","ncText","ncModeChat"];
    private static var chatActive:Boolean = false;
    private static var chatOpen:Boolean = false;
    private static var chatSawFocus:Boolean = false;
    private static var chatOpenTick:int = 0;
    private static const CHAT_FOCUS_WAIT:int = 60;
    private static var chatHid:Array = [];
    private static var chatTpl:TextField = null;
    private static var chatTplSize:Number = 0;
    private static var chatNcDone:Dictionary = new Dictionary(true);
    private static var chatNcCount:int = 0;
    private static var bagDone:Dictionary = new Dictionary(true);
    private static var bagClearOf:Dictionary = new Dictionary(true);
    private static const MH_SKILL_LIFT:Number = 4;
    private static const BAG_SEARCH_Y:Number = 36;
    private static const BAG_SEARCH_H:Number = 32;
    private static const BAG_FONT:int = 16;
    private static const BAG_TAB_H:Number = 24;
    private static const BAG_TAB_TOP:Number = 70;
    private static const BAG_LIST_Y:Number = 100;
    private static const BAG_LIST_H:Number = 336;
    private static const BAG_TABS_SHOWN:int = 3;
    private static const BAG_DRAG_MIN:Number = 8;
    private static var bagTabOf:Dictionary = new Dictionary(true);
    private static var bagDrag:Object = null;
    private static var bagEatStage:Stage = null;
    private static var qpRoot:Sprite = null;
    private static var qpFrameMc:* = null;
    private static var qpHid:Dictionary = new Dictionary(true);
    private static var qpStack:DisplayObjectContainer = null;
    private static var qpBg:* = null;
    private static var qpTitleTf:TextField = null;
    private static var qpNameTf:TextField = null;
    private static var qpNameFail:Boolean = false;
    private static var qpListView:Sprite = null;
    private static var qpListBox:Sprite = null;
    private static var qpListBar:Shape = null;
    private static var qpDetView:Sprite = null;
    private static var qpDetBox:Sprite = null;
    private static var qpDetBar:Shape = null;
    private static var qpBtnRow:Sprite = null;
    private static var qpStep:* = null;
    private static var qpCards:Array = [];
    private static var qpRowId:Dictionary = new Dictionary(true);
    private static var qpRowItem:Dictionary = new Dictionary(true);
    private static var qpBoxH:Dictionary = new Dictionary(true);
    private static var qpIds:Array = [];
    private static var qpLoadKey:String = "";
    private static var qpLoadAt:int = 0;
    private static var qpLoadGone:Boolean = false;
    private static var qpSel:String = "";
    private static var qpChoice:int = -1;
    private static var qpSig:String = "";
    private static var qpMode:String = "";
    private static var qpCan:Boolean = false;
    private static var qpMax:int = 0;
    private static var qpEquipped:Boolean = false;
    private static var qpErr:String = "";
    private static var qpW:Number = 0;
    private static var qpH:Number = 0;
    private static var qpListW:Number = 0;
    private static var qpListH:Number = 0;
    private static var qpDetX:Number = 0;
    private static var qpDetW:Number = 0;
    private static var qpDetH:Number = 0;
    private static var qpDrag:Object = null;
    private static var qpDragStage:Stage = null;
    private static var qpEat:Boolean = false;
    private static var qpWait:int = 0;
    private static var qpMail:* = undefined;
    private static var qpFailed:Dictionary = new Dictionary(true);
    private static var qpDetFor:String = "";
    private static var qpStepBox:Sprite = null;
    private static var qpStepVal:int = 1;
    private static var qpStepMax:int = 1;
    private static var qpStepLabel:TextField = null;
    private static var qpCardsTick:Boolean = true;
    private static const QP_TOP:Number = 46;
    private static var qpInfo:Sprite = null;
    private static var qpInfoItem:* = null;
    private static var qpNoteKey:String = "";
    private static var qpNoteRepeat:int = 0;
    private static var qpOriginNames:Object = {};
    private static var qpGiverSrc:* = null;
    private static var qpGiverT:int = 0;
    private static var qpGiverName:String = "";
    private static var qpDrops:Object = {};
    private static var qpDropQueue:Array = [];
    private static var qpDropBusy:Object = null;
    private static var qpDropNext:int = 0;
    private static var qpDropMap:String = "";
    private static var qpDropAsked:int = 0;
    private static var qpDropGot:int = 0;
    private static var qpDropSfc:* = null;
    private static var qpShops:Object = {};
    private static var qpShopRef:* = null;
    private static var qpOrigins:Object = {};
    private static var qpTab:String = "p";
    private static var qpLevel:String = "";
    private static var qpGivers:Array = [];
    private static var qpQGiver:Object = {};
    private static var qpGiverPic:BitmapData = null;
    private static var qpGiverKey:String = "";
    private static var qpAsked:Object = {};
    private static var qpSelMode:Boolean = false;
    private static var qpPicked:Object = {};
    private static var qpShown:Array = [];
    private static var qpScrollMem:Object = {};
    private static var qpPress:Object = null;
    private static var qpReorder:Object = null;
    private static var qpDropAnim:Object = null;
    private static var qpSlotMark:Shape = null;
    private static var qpFlash:Object = null;
    private static var qpMemberBd:BitmapData = null;
    private static var qpMemberTried:Boolean = false;
    private static var qpPollT:int = 0;
    private static var qpJob:Object = null;
    private static var qpJobMsg:String = "";
    private static var qpJobMsgT:int = 0;
    private static var qpJobUi:Object = null;
    private static var qpKeepT:int = 0;
    private static var qpReloadT:int = 0;
    private static var qpPrefs:Object = null;
    private static var qpPrefsFor:String = "";
    private static var qpTabBar:Sprite = null;
    private static var qpActBar:Sprite = null;
    private static var qpListTop:Number = 0;
    private static var qpConfirm:* = null;
    private static var qpRowGiver:Dictionary = new Dictionary(true);
    private static var qpGiverCache:Object = null;
    private static var qpGiverScanSrc:* = null;
    private static var qpGiverScanT:int = 0;
    private static var qpConfirmLayer:Sprite = null;
    private static var qpConfirmDoneT:int = 0;
    private static var qpTrk:Object = null;
    private static const QP_NOT_NAMES:Array = ["quests","quest","shop","shops","merge","back","close","exit","talk","ok","yes","no","accept","next","more","leave","bye","goodbye","continue","travel","enter"];
    private static var qpPlaque:Sprite = null;
    private static var qpGripX:Dictionary = new Dictionary(true);
    private static var qpShownGivers:Array = [];
    private static const QP_PLAQUE_Y:Number = -18;
    private static const QP_PLAQUE_H:Number = 46;
    private static const QP_PREF_KEY:String = "mvsQuestPrefs";
    private static const QP_GIVER_H:Number = 58;
    private static const QP_BACK_H:Number = 40;
    private static const QP_REQ_H:Number = 40;
    private static const QP_ROW_H:Number = 48;
    private static const QP_GOLD:uint = 16763955;
    private static const QP_TRIM:uint = 13145646;
    private static var mhOptRowOf:Object = {};
    private static var mhOptTagOf:Dictionary = new Dictionary(true);
    private static var mhGuide:Sprite = null;
    private static var mhGuideKnob:Shape = null;
    private static var mhGuideT:Number = 0;
    private static var mhOptTick:int = 0;
    private static var mhOptRows:Dictionary = new Dictionary(true);
    private static var mhOptSynced:Boolean = false;
    private static var mhStreamOn:Boolean = false;
    private static var mhStreamHidden:Array = [];
    private static var mhStreamTexts:Array = [];
    private static var mhStreamScan:int = 0;
    private static var mhStreamName:String = "";
    private static var mhStreamGuild:String = "";
    private static var mhStreamUp:String = "";
    private static var mhStreamStage:Stage = null;
    private static var mhStreamSfc:* = null;
    private static const MH_STREAM_HOUSE:String = "MVS is the best!";
    private static function mhStreamAttachHooks(game:*):void {
        try {
            var st:Stage = game != null ? game.stage as Stage : null;
            if (st != null && st !== mhStreamStage) {
                if (mhStreamStage != null) {
                    mhStreamStage.removeEventListener(Event.EXIT_FRAME, mhStreamPostFrame);
                    mhStreamStage.removeEventListener(Event.RENDER, mhStreamPostFrame);
                }
                mhStreamStage = st;
                mhStreamStage.addEventListener(Event.EXIT_FRAME, mhStreamPostFrame, false, -9999, true);
                mhStreamStage.addEventListener(Event.RENDER, mhStreamPostFrame, false, -9999, true);
            }
        } catch (eSt:Error) {
        }
        try {
            var sfc:* = game != null ? game.sfc : null;
            if (sfc != null && sfc !== mhStreamSfc) {
                if (mhStreamSfc != null) {
                    mhStreamSfc.removeEventListener(SFSEvent.onExtensionResponse, mhStreamPostPacket);
                }
                mhStreamSfc = sfc;
                mhStreamSfc.addEventListener(SFSEvent.onExtensionResponse, mhStreamPostPacket, false, -9999, true);
            }
        } catch (eSfc:Error) {
        }
    }
    private static function mhStreamDetachHooks():void {
        try {
            if (mhStreamStage != null) {
                mhStreamStage.removeEventListener(Event.EXIT_FRAME, mhStreamPostFrame);
                mhStreamStage.removeEventListener(Event.RENDER, mhStreamPostFrame);
            }
        } catch (eSt:Error) {
        }
        try {
            if (mhStreamSfc != null) {
                mhStreamSfc.removeEventListener(SFSEvent.onExtensionResponse, mhStreamPostPacket);
            }
        } catch (eSfc:Error) {
        }
        mhStreamStage = null;
        mhStreamSfc = null;
    }
    private static function mhStreamPostFrame(e:Event):void {
        if (!mhStreamOn || mhStreamName.length == 0) return;
        try {
            var game:* = Main.instance != null ? Main.instance.getGame() : null;
            if (game != null) mhStreamerMaskNames(game);
        } catch (err:Error) {
        }
    }
    private static function mhStreamPostPacket(e:*):void {
        if (!mhStreamOn || mhStreamName.length == 0) return;
        try {
            var game:* = Main.instance != null ? Main.instance.getGame() : null;
            if (game != null) mhStreamerMaskNames(game);
        } catch (err:Error) {
        }
    }
    private static var mhStreamTick:int = 0;
    private static var mhStreamNodes:int = 0;
        private static var mhStreamSkip:DisplayObject = null;
private static function mhStreamMaskTree(c:DisplayObjectContainer, depth:int, needles:Array, puts:Array) : void
    {
       var d:DisplayObject = null;
       var tf:TextField = null;
       var cc:DisplayObjectContainer = null;
       var s:String = null;
       var at:int = 0;
       var n:int = 0;
       var i:int = 0;
       if(c == null || !c.visible || c.stage == null || depth > 24)
       {
          return;
       }
       while(i < c.numChildren && mhStreamNodes < 6000)
       {
          d = c.getChildAt(i);
          i++;
          mhStreamNodes++;
          tf = d as TextField;
          if(tf != null)
          {
             n = 0;
             while(n < needles.length)
             {
                s = tf.text;
                at = s.toUpperCase().indexOf(String(needles[n]));
                if(at >= 0 && String(puts[n]).toUpperCase() != String(needles[n]))
                {
                   tf.text = s.substr(0,at) + String(puts[n]) + s.substr(at + String(needles[n]).length);
                }
                n++;
             }
             continue;
          }
          cc = d as DisplayObjectContainer;
          if(cc != null && cc.visible && cc != mhStreamSkip)
          {
             try
             {
                if("text" in cc && cc["text"] is String)
                {
                   n = 0;
                   while(n < needles.length)
                   {
                      s = String(cc["text"]);
                      at = s.toUpperCase().indexOf(String(needles[n]));
                      if(at >= 0 && String(puts[n]).toUpperCase() != String(needles[n]))
                      {
                         cc["text"] = s.substr(0,at) + String(puts[n]) + s.substr(at + String(needles[n]).length);
                      }
                      n++;
                   }
                }
             }
             catch(et:Error)
             {
             }
             mhStreamMaskTree(cc,depth + 1,needles,puts);
          }
       }
    }
    private static function mhStreamMaskWindows(game:*, realUp:String) : void
    {
       var needles:Array = null;
       var puts:Array = null;
       var guild:String = "";
       if(++mhStreamTick % 12 != 0 || realUp.length == 0)
       {
          return;
       }
       needles = [realUp];
       puts = [mhStreamName];
       try
       {
          guild = String(game.world.myAvatar.objData.guild.Name);
       }
       catch(eg:Error)
       {
          guild = "";
       }
       if(guild.length >= 3 && guild != "null" && guild != "undefined" && mhStreamGuild.length > 0)
       {
          needles.push(guild.toUpperCase());
          puts.push(mhStreamGuild);
       }
       mhStreamNodes = 0;
       try
       {
          mhStreamSkip = game.world as DisplayObject;
          mhStreamMaskTree(game.stage as DisplayObjectContainer,0,needles,puts);
       }
       catch(ew:Error)
       {
          mvsNote("streamWindows",ew);
       }
    }
    private static function mhStreamerMaskNames(game:*):void {
        var name:String = mhStreamName;
        var guild:String = mhStreamGuild;
        var up:String = mhStreamUp;
        var real:String = "";
        try {
            real = String(game.world.myAvatar.objData.strUsername);
        } catch (e1:Error) {
        }
        try {
            var ti:* = game.world.myAvatar.pMC.pname.ti;
            var want:String = (String(ti.text).indexOf("<AFK> ") == 0 ? "<AFK> " : "") + name;
            if (ti.text != want) {
                ti.text = want;
            }
            var tg:* = game.world.myAvatar.pMC.pname.tg;
            if (tg.text != "< " + guild + " >") {
                tg.text = "< " + guild + " >";
            }
        } catch (e2:Error) {
        }
        try {
            if (game.ui.mcPortrait.strName.text != up) {
                game.ui.mcPortrait.strName.text = up;
            }
        } catch (e3:Error) {
        }
        var realUp:String = real.length > 0 ? real.toUpperCase() : "";
        try {
            var tn:* = game.ui.mcPortraitTarget.strName;
            if (realUp.length > 0 && String(tn.text).toUpperCase() == realUp) {
                tn.text = up;
            }
        } catch (e4:Error) {
        }
        try {
            var party:* = game.ui.mcParty;
            if (party != null && realUp.length > 0 && party is DisplayObjectContainer) {
                var pc:DisplayObjectContainer = DisplayObjectContainer(party);
                for (var pi:int = 0; pi < pc.numChildren; pi++) {
                    var ch:* = pc.getChildAt(pi);
                    if (ch != null && "strName" in ch && ch.strName != null && String(ch.strName.text).toUpperCase() == realUp) {
                        ch.strName.text = up;
                    }
                }
            }
        } catch (e5:Error) {
        }
       mhStreamMaskWindows(game,real.length > 0 ? real.toUpperCase() : "");
    }
    private static function mhStreamer(game:*):void {
        var cfg:Array = null;
        try {
            var raw:* = game.litePreference.data.mvsStreamer;
            if (raw is String && String(raw).length > 0) {
                cfg = String(raw).split("\t");
                if (cfg.length < 3 || new Date().time - Number(cfg[2]) > 30000) {
                    cfg = null;
                }
            }
        } catch (e0:Error) {
        }
        if (cfg == null) {
            if (mhStreamOn) {
                mhStreamerOff();
            }
            return;
        }
        mhStreamOn = true;
        mhStreamName = String(cfg[0]);
        mhStreamGuild = String(cfg[1]);
        mhStreamUp = mhStreamName.toUpperCase();
        mhStreamAttachHooks(game);
        try {
            if (game.stage != null) game.stage.invalidate();
        } catch (eInv:Error) {
        }
        try {
            mhStreamLogin(game, mhStreamName);
        } catch (eLogin:Error) {
        }
        mhStreamerMaskNames(game);
        var real:String = "";
        try {
            real = String(game.world.myAvatar.objData.strUsername);
        } catch (e1:Error) {
        }
        if (mhChatMode(game) == 1) {
            mhStreamHide(game, ["ui", "nc"]);
        } else {
            mhStreamHide(game, ["ui", "mcInterface", "t1"]);
            mhStreamHide(game, ["ui", "mcInterface", "te"]);
        }
        if (++mhStreamScan >= 30) {
            mhStreamScan = 0;
            try {
                if (String(game.world.strMapName).toLowerCase().indexOf("house") == 0 && real.length > 0) {
                    mhStreamHouse(game.world as DisplayObjectContainer, real.toLowerCase(), 0);
                    mhStreamHouse(game.ui as DisplayObjectContainer, real.toLowerCase(), 0);
                }
            } catch (e5:Error) {
            }
        }
    }
    private static function mhChatMode(game:*):int {
        try {
            return int(game.intChatMode);
        } catch (e:Error) {
        }
        return 0;
    }
    private static var mhChatStuck:Boolean = true;
    private static function mhChatRestore(game:*):void {
        if (game == null || game.ui == null) return;
        if (mhChatMode(game) == 1) {
            var sub:int = 0;
            try {
                sub = int(game.chatF.iChatMode);
            } catch (e0:Error) {
            }
            try {
                game.ui.nc.visible = sub != 2;
            } catch (e1:Error) {
            }
        } else {
            try {
                game.ui.nc.visible = false;
            } catch (e2:Error) {
            }
            try {
                if (!game.ui.mcInterface.t1.visible && mhChatStuck) game.ui.mcInterface.t1.visible = true;
            } catch (e3:Error) {
            }
            try {
                game.ui.mcInterface.te.visible = game.stage != null && game.stage.focus == game.ui.mcInterface.te;
            } catch (e4:Error) {
            }
        }
    }
    private static function mhStreamHide(game:*, path:Array):void {
        try {
            var o:* = game;
            for each (var k:String in path) {
                o = o[k];
            }
            if (o != null && o.visible) {
                o.visible = false;
                if (mhStreamHidden.indexOf(o) < 0) {
                    mhStreamHidden.push(o);
                }
            }
        } catch (e:Error) {
        }
    }
    private static function mhStreamHouse(c:DisplayObjectContainer, real:String, depth:int):void {
        if (c == null || depth > 8) {
            return;
        }
        for (var i:int = 0; i < c.numChildren; i++) {
            var d:DisplayObject = c.getChildAt(i);
            if (d is TextField) {
                var t:String = TextField(d).text;
                var low:String = t.toLowerCase();
                if (low.indexOf(real) >= 0 && low.indexOf("house") >= 0) {
                    mhStreamTexts.push([d, t]);
                    TextField(d).text = MH_STREAM_HOUSE;
                }
            } else if (d is DisplayObjectContainer) {
                mhStreamHouse(DisplayObjectContainer(d), real, depth + 1);
            }
        }
    }
    private static var mhLoginNi:TextField = null;
    private static var mhLoginReal:String = null;
    private static var mhLoginAliasText:String = null;
    private static var mhLoginBtn:* = null;
    private static var mhLoginLocked:Array = [];
    private static function mhLoginLock(tf:TextField, locked:Boolean):void {
        var t:String = locked ? "dynamic" : "input";
        if (tf.type != t) tf.type = t;
        if (tf.selectable == locked) tf.selectable = !locked;
        if (tf.mouseEnabled == locked) tf.mouseEnabled = !locked;
        if (tf.tabEnabled == locked) tf.tabEnabled = !locked;
    }
    private static function mhStreamLogin(game:*, alias:String):void {
        var lg:* = null;
        try {
            lg = game.mcLogin;
        } catch (e0:Error) {
        }
        var ni:TextField = lg != null && lg.stage != null ? lg.ni as TextField : null;
        var pi:TextField = lg != null && lg.stage != null ? lg.pi as TextField : null;
        if (ni == null || ni.parent == null) {
            mhStreamLoginOff();
            return;
        }
        if (ni != mhLoginNi) {
            mhStreamLoginOff();
            mhLoginNi = ni;
            mhLoginReal = null;
            mhLoginBtn = lg.btnLogin;
            if (mhLoginBtn != null) {
                mhLoginBtn.addEventListener(MouseEvent.CLICK, mhLoginBefore, false, 1000);
                mhLoginBtn.addEventListener(MouseEvent.CLICK, mhLoginAfter, false, -1000);
            }
            ni.stage.addEventListener(Event.EXIT_FRAME, mhLoginExitFrame, false, 0, true);
        }
        mhLoginAliasText = alias;
        mhLoginLock(ni, true);
        if (pi != null) mhLoginLock(pi, true);
        mhLoginLocked = [ni, pi];
        if (ni.stage != null && (ni.stage.focus == ni || ni.stage.focus == pi)) ni.stage.focus = null;
        if (!ni.visible) ni.visible = true;
        mhLoginShowAlias();
    }
    private static function mhLoginShowAlias():void {
        var ni:TextField = mhLoginNi;
        if (ni == null || mhLoginAliasText == null) return;
        if (ni.text != mhLoginAliasText) {
            mhLoginReal = ni.text;
            ni.text = mhLoginAliasText;
        }
    }
    private static function mhLoginExitFrame(e:Event):void {
        try {
            mhLoginShowAlias();
        } catch (err:Error) {
        }
    }
    private static function mhLoginBefore(e:MouseEvent):void {
        try {
            if (mhLoginNi != null && mhLoginReal != null && mhLoginNi.text == mhLoginAliasText) mhLoginNi.text = mhLoginReal;
        } catch (err:Error) {
        }
    }
    private static function mhLoginAfter(e:MouseEvent):void {
        try {
            mhLoginShowAlias();
        } catch (err:Error) {
        }
    }
    private static function mhStreamLoginOff():void {
        try {
            if (mhLoginNi != null && mhLoginReal != null && mhLoginNi.text == mhLoginAliasText) mhLoginNi.text = mhLoginReal;
            if (mhLoginNi != null && mhLoginNi.stage != null) mhLoginNi.stage.removeEventListener(Event.EXIT_FRAME, mhLoginExitFrame);
            if (mhLoginBtn != null) {
                mhLoginBtn.removeEventListener(MouseEvent.CLICK, mhLoginBefore);
                mhLoginBtn.removeEventListener(MouseEvent.CLICK, mhLoginAfter);
            }
        } catch (e0:Error) {
        }
        mhLoginNi = null;
        mhLoginReal = null;
        mhLoginAliasText = null;
        mhLoginBtn = null;
        for each (var f:* in mhLoginLocked) {
            try {
                if (f != null) mhLoginLock(TextField(f), false);
            } catch (e:Error) {
            }
        }
        mhLoginLocked = [];
    }
    private static function mhStreamerOff():void {
        mhStreamOn = false;
        mhStreamName = "";
        mhStreamGuild = "";
        mhStreamUp = "";
        mhStreamDetachHooks();
        try {
            mhStreamLoginOff();
        } catch (eLoginOff:Error) {
        }
        for each (var o:* in mhStreamHidden) {
            try {
                o.visible = true;
            } catch (e:Error) {
            }
        }
        mhStreamHidden = [];
        for each (var p:Array in mhStreamTexts) {
            try {
                if (TextField(p[0]).text == MH_STREAM_HOUSE) {
                    TextField(p[0]).text = String(p[1]);
                }
            } catch (e2:Error) {
            }
        }
        try {
            mhChatRestore(Main.instance.getGame());
        } catch (eChat:Error) {
        }
        mhChatStuck = false;
        mhStreamTexts = [];
    }
    private static function mvsOpt(game:*, key:String):Boolean {
        try {
            return MH_DEFAULT_OFF[key] === true ? game.litePreference.data.dOptions[key] === true : game.litePreference.data.dOptions[key] !== false;
        } catch (e:Error) {
            mvsLastErr = "optRaw: " + e.message;
        }
        return MH_DEFAULT_OFF[key] !== true;
    }
    private static function mvsOptRaw(game:*, key:String):Boolean {
        return mvsOpt(game, key);
    }
    private static function mhLayoutOn(game:*):Boolean {
        return mvsOpt(game, "mvsMobileLayout");
    }
    private static function mhOptLabel(game:*, o:Array):String {
        return o[1] + ": " + (mvsOpt(game, o[0]) ? "On" : "Off");
    }
    private static function mhOptFor(text:String):Array {
        for each (var o:Array in MH_OPTS) {
            if (text == o[1] || text.indexOf(o[1] + ":") == 0) {
                return o;
            }
        }
        return null;
    }
    private static function mhOptSync(game:*):void {
        if (mhOptSynced || game == null || game.litePreference == null || game.litePreference.data == null) {
            return;
        }
        mhOptSynced = true;
        for each (var o:Array in MH_OPTS) {
            mhOptSend(o[0], mvsOpt(game, o[0]));
        }
    }
    private static function mhOptSend(key:String, on:Boolean):void {
        try {
            skua.Main.instance.external.call("mvsOption", key + ":" + (on ? "on" : "off"));
        } catch (e:Error) {
        }
    }
    private static function mhOptions(game:*):void {
        if (++mhOptTick % 10 != 0) {
            return;
        }
        var win:* = mhFind(game.ui as DisplayObjectContainer, "mcOption", 0);
        if (win == null || win.stage == null || !win.visible) {
            return;
        }
        var searching:Boolean = false;
        var q:String = "";
        try {
            q = String(win.bg2.txtSearch.text);
            searching = q.length > 0;
        } catch (es:Error) {
        }
        if (!searching) {
            mhOptQ = "";
            if (mhOptInsert(game)) {
                win.redraw(game.litePref);
            }
        } else if (mhOptInsert(game) || q != mhOptQ) {
            mhOptQ = q;
            win.redraw(mhOptFilter(game.litePref as Array, q));
        }
        mhOptionRows(win as DisplayObjectContainer, game, 0);
        mhOptPlace(win);
        mhOptBig(win, game);
    }
    private static var mhOptPlaced:Dictionary = new Dictionary(true);
    private static var mhOptQ:String = "";
    private static function mhOptFilter(list:Array, q:String):Array {
        var out:Array = [];
        var low:String = q.toLowerCase();
        for each (var o:* in list) {
            if (o != null && o.strName != null && (String(o.strName).toLowerCase().indexOf(low) >= 0 || low == "mvs" && mhOptFor(String(o.strName)) != null)) {
                out.push(o);
            }
        }
        return out;
    }
    private static function mhOptPlace(win:*):void {
        var list:DisplayObjectContainer = win.optionList as DisplayObjectContainer;
        if (list == null || mhOptPlaced[list] != null || list.numChildren == 0) {
            return;
        }
        var items:Array = [];
        for (var i:int = 0; i < list.numChildren; i++) {
            items.push(list.getChildAt(i));
        }
        items.sortOn("y", Array.NUMERIC);
        var top:Number = DisplayObject(items[0]).y;
        var mine:Array = [];
        var rest:Array = [];
        for each (var d:* in items) {
            var o:Array = !mhIsHeader(d) && ("txtName" in d) && d.txtName != null ? mhOptFor(String(d.txtName.text)) : null;
            if (o != null) {
                mine.push({"row": d, "at": MH_OPTS.indexOf(o)});
            } else {
                rest.push(d);
            }
        }
        if (mine.length == 0 || rest.length == 0 || !mhIsHeader(rest[0])) {
            return;
        }
        mhOptPlaced[list] = true;
        mine.sortOn("at", Array.NUMERIC);
        var kept:Array = [];
        for (i = 0; i < rest.length; i++) {
            if (i > 0 && mhIsHeader(rest[i]) && (i == rest.length - 1 || mhIsHeader(rest[i + 1]))) {
                list.removeChild(rest[i]);
                continue;
            }
            kept.push(rest[i]);
        }
        var rowX:Number = kept.length > 1 ? DisplayObject(kept[1]).x : DisplayObject(mine[0].row).x;
        for (i = mine.length - 1; i >= 0; i--) {
            DisplayObject(mine[i].row).x = rowX;
            kept.splice(1, 0, mine[i].row);
        }
        var y:Number = top;
        for each (var e:DisplayObject in kept) {
            e.y = y;
            y += mhOptPitch(e);
        }
        try {
            win.dRun = list.height - win.bg2.cntMask.height + 5;
        } catch (err:Error) {
        }
    }
    private static function mhIsHeader(d:*):Boolean {
        return getQualifiedClassName(d).indexOf("RowHeader") >= 0;
    }
    private static function mhOptInsert(game:*):Boolean {
        var list:Array = game.litePref as Array;
        if (list == null) {
            return false;
        }
        var added:Boolean = false;
        for each (var o:Array in MH_OPTS) {
            var have:Boolean = false;
            for (var i:int = 0; i < list.length; i++) {
                if (list[i] != null && mhOptFor(String(list[i].strName)) == o) {
                    have = true;
                    break;
                }
            }
            if (!have) {
                list.push({"strName": mhOptLabel(game, o), "btn": true, "sDesc": o[2]});
                added = true;
            }
        }
        return added;
    }
    private static function mhOptionRows(c:DisplayObjectContainer, game:*, depth:int):void {
        for (var i:int = 0; i < c.numChildren; i++) {
            var d:DisplayObject = c.getChildAt(i);
            if (getQualifiedClassName(d) == "liteAssets.listOptionsItem::listOptionsItemBtn") {
                var row:* = d;
                var ro:Array = row.txtName != null ? mhOptFor(String(row.txtName.text)) : null;
                if (ro == null) {
                    continue;
                }
                if (mhOptRows[row] == null) {
                    mhOptRows[row] = true;
                    row.btnActive.addEventListener(MouseEvent.CLICK, mhOptTap, false, 0, true);
                    var tag:Sprite = mhTag();
                    tag.x = Math.round(row.txtName.x + row.txtName.textWidth + 8);
                    tag.y = Math.round(row.txtName.y + 3);
                    row.addChild(tag);
                    mhOptTagOf[row] = tag;
                    var q:Sprite = mhHelpButton(ro);
                    q.x = Math.round(tag.x + tag.width + 6);
                    q.y = Math.round(tag.y - 2);
                    row.addChild(q);
                    mhOptHelpOf[row] = q;
                }
                mhOptRowOf[ro[0]] = row;
                mhOptLook(row, mvsOpt(game, ro[0]));
                continue;
            }
            if (depth < 7 && d is DisplayObjectContainer) {
                mhOptionRows(d as DisplayObjectContainer, game, depth + 1);
            }
        }
    }
    private static function mhOptTap(e:MouseEvent):void {
        try {
            var game:* = skua.Main.instance.getGame();
            var row:* = e.currentTarget.parent;
            var o:Array = mhOptFor(String(row.txtName.text));
            if (o != null) {
                mhOptSet(game, o, !mvsOpt(game, o[0]));
            }
        } catch (err:Error) {
        }
    }
    private static function mhOptSet(game:*, o:Array, on:Boolean):void {
        game.litePreference.data.dOptions[o[0]] = on;
        game.litePreference.flush();
        for each (var entry:* in game.litePref) {
            if (entry != null && mhOptFor(String(entry.strName)) == o) {
                entry.strName = mhOptLabel(game, o);
            }
        }
        var row:* = mhOptRowOf[o[0]];
        if (row != null && row.txtName != null) {
            row.txtName.text = mhOptLabel(game, o);
            mhOptLook(row, on);
        }
        mhOptSend(o[0], on);
    }
    private static function mhOptLook(row:*, on:Boolean):void {
        try {
            row.btnActive.transform.colorTransform = on ? new ColorTransform() : new ColorTransform(0.4, 0.34, 0.34, 1, 20, 14, 14, 0);
            row.txtName.alpha = on ? 1 : 0.6;
            var tag:Sprite = mhOptTagOf[row] as Sprite;
            if (tag != null) {
                tag.alpha = on ? 1 : 0.55;
            }
        } catch (err:Error) {
        }
    }
    private static function mhHelpButton(o:Array):Sprite {
        var b:Sprite = new Sprite();
        b.buttonMode = true;
        b.useHandCursor = true;
        var g:Graphics = b.graphics;
        g.beginFill(0x000000, 0);
        g.drawRect(-5, -5, 25, 25);
        g.endFill();
        g.lineStyle(1.5, 0xD9B25A, 1);
        g.beginFill(0x1C1406, 1);
        g.drawCircle(7.5, 7.5, 7.5);
        g.endFill();
        var tf:TextField = mhText("?", 10, 0xF4DC98, true);
        tf.x = 7.5 - tf.width / 2;
        tf.y = 7.5 - tf.height / 2;
        tf.mouseEnabled = false;
        b.addChild(tf);
        b.addEventListener(MouseEvent.CLICK, function (e:MouseEvent):void {
            e.stopPropagation();
            mhGuideShow(o, b.stage);
        }, false, 0, true);
        return b;
    }
    private static function mhText(text:String, size:Number, color:uint, bold:Boolean, width:Number = 0, font:String = "Arial"):TextField {
        var tf:TextField = new TextField();
        tf.selectable = false;
        tf.defaultTextFormat = new TextFormat(font, size, color, bold);
        if (width > 0) {
            tf.wordWrap = true;
            tf.multiline = true;
            tf.width = width;
        }
        tf.autoSize = "left";
        tf.text = text;
        return tf;
    }
    private static function mhPill(label:String, red:Boolean, w:Number):Sprite {
        var p:Sprite = new Sprite();
        p.buttonMode = true;
        var g:Graphics = p.graphics;
        g.lineStyle(2, red ? 0xE7B65A : 0x7A6440, 1);
        g.beginFill(red ? 0xC8261B : 0x3E2C2C, 1);
        g.drawRoundRect(0, 0, w, 24, 8, 8);
        g.endFill();
        var tf:TextField = mhText(label, 11, red ? 0xFFFFFF : 0xD8CACA, true);
        tf.x = (w - tf.width) / 2;
        tf.y = (24 - tf.height) / 2;
        tf.mouseEnabled = false;
        p.addChild(tf);
        return p;
    }
    private static function mhGuideClose(e:Event = null):void {
        if (mhGuide != null) {
            mhGuide.removeEventListener(Event.ENTER_FRAME, mhGuideFrame);
            if (mhGuide.parent != null) {
                mhGuide.parent.removeChild(mhGuide);
            }
        }
        mhGuide = null;
        mhGuideKnob = null;
    }
    private static function mhGuideFrame(e:Event):void {
        if (mhGuideKnob == null) {
            return;
        }
        mhGuideT += 0.08;
        mhGuideKnob.x = Math.cos(mhGuideT) * 10;
        mhGuideKnob.y = Math.sin(mhGuideT * 1.3) * 8;
    }
    private static function mhGuideShow(o:Array, st:*):void {
        mhGuideClose();
        if (st == null) {
            return;
        }
        var game:* = skua.Main.instance.getGame();
        var on:Boolean = mvsOpt(game, o[0]);
        var W:Number = st.stageWidth > 0 ? st.stageWidth : 960;
        var H:Number = st.stageHeight > 0 ? st.stageHeight : 550;
        var root:Sprite = new Sprite();
        var shade:Sprite = new Sprite();
        shade.graphics.beginFill(0x000000, 0.45);
        shade.graphics.drawRect(0, 0, W, H);
        shade.graphics.endFill();
        shade.addEventListener(MouseEvent.CLICK, mhGuideClose, false, 0, true);
        root.addChild(shade);
        var pw:Number = 300;
        var panel:Sprite = new Sprite();
        root.addChild(panel);
        var y:Number = 12;
        var title:TextField = mhText(o[1], 16, 0xF4E2B0, false, 0, "_serif");
        title.x = 14;
        title.y = y;
        panel.addChild(title);
        var close:Sprite = mhPill("X", true, 24);
        close.x = pw - 36;
        close.y = y;
        close.addEventListener(MouseEvent.CLICK, mhGuideClose, false, 0, true);
        panel.addChild(close);
        y += 30;
        var what:String = String(o[2]);
        if (what.indexOf("MVS: ") == 0) {
            what = what.substr(5);
        }
        var body:TextField = mhText(what, 11, 0xE4E4E4, false, pw - 28);
        body.x = 14;
        body.y = y;
        panel.addChild(body);
        y += body.height + 8;
        if (o[0] == "mvsJoystick") {
            var dw:Number = pw - 28;
            var demo:Sprite = new Sprite();
            var dg:Graphics = demo.graphics;
            dg.lineStyle(1, 0x4A3A1A, 1);
            dg.beginFill(0x15151C, 1);
            dg.drawRoundRect(0, 0, dw, 92, 8, 8);
            dg.endFill();
            dg.lineStyle(0, 0, 0);
            dg.beginFill(0xE8C15A, 0.16);
            dg.drawRect(1, 1, dw * 0.35, 90);
            dg.endFill();
            dg.lineStyle(1.5, 0xE8C15A, 0.9);
            dg.moveTo(dw * 0.35, 4);
            dg.lineTo(dw * 0.35, 88);
            dg.lineStyle(1.5, 0xFFFFFF, 0.6);
            dg.drawCircle(46, 54, 22);
            dg.lineStyle(0, 0, 0);
            dg.beginFill(0x7AA7FF, 1);
            dg.drawRoundRect(170, 36, 14, 30, 6, 6);
            dg.endFill();
            var zl:TextField = mhText("left 35%", 9, 0xF4DC98, false);
            zl.x = 5;
            zl.y = 3;
            demo.addChild(zl);
            var knobHolder:Sprite = new Sprite();
            knobHolder.x = 46;
            knobHolder.y = 54;
            mhGuideKnob = new Shape();
            mhGuideKnob.graphics.beginFill(0xFFFFFF, 1);
            mhGuideKnob.graphics.drawCircle(0, 0, 9);
            mhGuideKnob.graphics.endFill();
            knobHolder.addChild(mhGuideKnob);
            demo.addChild(knobHolder);
            demo.x = 14;
            demo.y = y;
            panel.addChild(demo);
            y += 100;
        }
        var texts:Array = MH_OPT_ONOFF[o[0]] as Array;
        if (texts != null) {
            for (var i:int = 0; i < 2; i++) {
                var h:TextField = mhText(i == 0 ? "WHEN ON" : "WHEN OFF", 10, 0xE8C15A, true);
                h.x = 14;
                h.y = y;
                panel.addChild(h);
                y += h.height;
                var t:TextField = mhText(String(texts[i]), 11, 0xE4E4E4, false, pw - 28);
                t.x = 14;
                t.y = y;
                panel.addChild(t);
                y += t.height + 6;
            }
        }
        y += 4;
        var bw:Number = (pw - 38) / 2;
        var turn:Sprite = mhPill(on ? "Turn off" : "Turn on", !on, bw);
        turn.x = 14;
        turn.y = y;
        turn.addEventListener(MouseEvent.CLICK, function (e:MouseEvent):void {
            mhOptSet(game, o, !mvsOpt(game, o[0]));
            mhGuideClose();
        }, false, 0, true);
        panel.addChild(turn);
        var ok:Sprite = mhPill("Got it", true, bw);
        ok.x = 24 + bw;
        ok.y = y;
        ok.addEventListener(MouseEvent.CLICK, mhGuideClose, false, 0, true);
        panel.addChild(ok);
        y += 36;
        var pg:Graphics = panel.graphics;
        pg.lineStyle(3, 0xC99A3A, 1);
        pg.beginFill(0x0A0806, 0.97);
        pg.drawRoundRect(0, 0, pw, y, 16, 16);
        pg.endFill();
        pg.lineStyle(1, 0x3B2B0E, 1);
        pg.drawRoundRect(4, 4, pw - 8, y - 8, 12, 12);
        panel.x = Math.round((W - pw) / 2);
        panel.y = Math.max(6, Math.round((H - y) / 2));
        mhGuide = root;
        root.addEventListener(Event.ENTER_FRAME, mhGuideFrame, false, 0, true);
        st.addChild(root);
    }
    private static const MH_JOY_ZONE:Rectangle = new Rectangle(0, 0, 336, 500);
    private static var mhJoyTick:int = 0;
    private static var mhJoy:* = null;
    private static var mhJoyGame:Rectangle = null;
    private static var mhJoyOurs:Rectangle = null;
    private static function mhJoystick(game:*, on:Boolean):void {
        if (++mhJoyTick % 15 != 0) {
            return;
        }
        if (mhJoy == null || mhJoy.stage == null) {
            mhJoy = mhFind(game.ui as DisplayObjectContainer, "liteAssets.mobile::Joystick", 0);
            mhJoyGame = null;
            mhJoyOurs = null;
            if (mhJoy == null) {
                return;
            }
        }
        var hit:DisplayObject = mhJoy.numChildren > 0 ? mhJoy.getChildAt(0) : null;
        if (hit == null || mhJoy.pressed) {
            return;
        }
        var now:Rectangle = hit.getBounds(mhJoy);
        if (mhJoyOurs == null || !mhRectNear(now, mhJoyOurs)) {
            mhJoyGame = now;
            mhJoyOurs = null;
        }
        if (!on) {
            if (mhJoyOurs != null && mhJoyGame != null) {
                mhJoy.setZone(mhJoyGame);
                mhJoyOurs = null;
            }
            return;
        }
        if (mhJoyOurs != null) {
            return;
        }
        var tl:Point = mhJoy.globalToLocal(new Point(MH_JOY_ZONE.x, MH_JOY_ZONE.y));
        var br:Point = mhJoy.globalToLocal(new Point(MH_JOY_ZONE.right, MH_JOY_ZONE.bottom));
        mhJoy.setZone(new Rectangle(tl.x, tl.y, br.x - tl.x, br.y - tl.y));
        mhJoyOurs = hit.getBounds(mhJoy);
    }
    private static function mhRectNear(a:Rectangle, b:Rectangle):Boolean {
        return Math.abs(a.x - b.x) < 1 && Math.abs(a.y - b.y) < 1 && Math.abs(a.width - b.width) < 1 && Math.abs(a.height - b.height) < 1;
    }
    private static function mhTag():Sprite {
        var s:Sprite = new Sprite();
        s.mouseEnabled = false;
        s.mouseChildren = false;
        var tf:TextField = new TextField();
        tf.selectable = false;
        tf.autoSize = "left";
        tf.defaultTextFormat = new TextFormat("Arial", 8, 0x1A140E, true);
        tf.text = "MVS";
        tf.x = 2;
        tf.y = -2;
        var g:Graphics = s.graphics;
        g.lineStyle(1, 0xFFE9A8, 1);
        g.beginFill(0xD9AE52, 1);
        g.drawRoundRect(0, 0, tf.width + 4, 11, 5, 5);
        g.endFill();
        s.addChild(tf);
        return s;
    }
    private static function mvsNote(where:String, e:Error) : void
    {
        mvsErrCount++;
        mvsLastErr = where + ": " + (e != null ? e.message : "unknown");
    }
    public static function uiErrors() : String
    {
        return mvsErrCount + "\t" + mvsLastErr;
    }
    private static function mvsNativeFrame(game:*) : void
    {
        mvsNativeTick++;
        try
        {
            chatFrame(game);
        }
        catch(e1:Error)
        {
            mvsNote("chat",e1);
        }
        if(mvsNativeTick % 3 != 0)
        {
            return;
        }
        try
        {
            bagFrame(game);
        }
        catch(e2:Error)
        {
            mvsNote("bag",e2);
        }
        try
        {
            questFrame(game);
        }
        catch(e3:Error)
        {
            mvsNote("quest",e3);
        }
    }
    private static function mhTfSize(tf:TextField, size:Number) : void
    {
        var f:TextFormat = tf.defaultTextFormat;
        f.size = size;
        tf.defaultTextFormat = f;
        if(tf.length > 0)
        {
            var all:TextFormat = new TextFormat();
            all.size = size;
            tf.setTextFormat(all);
        }
    }
    private static function mhOptPitch(d:*) : Number
    {
        var big:Boolean = mhBigRow[d] != null;
        if(mhIsHeader(d))
        {
            return big ? Math.round(MH_HEAD_H * MH_HEAD_K) : MH_HEAD_H;
        }
        return big ? MH_ROW_H * MH_ROW_K : MH_ROW_H;
    }
    private static function mhOptBig(win:*, game:*) : void
    {
        var list:DisplayObjectContainer = win.optionList as DisplayObjectContainer;
        if(list == null || list.numChildren == 0)
        {
            return;
        }
        var want:Boolean = mhOn && mvsOpt(game,"mvsOptRows");
        if(mhBigOf[list] === want || !want && mhBigOf[list] !== true)
        {
            mhBigOf[list] = want;
            mhOptMark(win,list,want);
            return;
        }
        var items:Array = [];
        var i:int = 0;
        while(i < list.numChildren)
        {
            items.push(list.getChildAt(i));
            i++;
        }
        items.sortOn("y",Array.NUMERIC);
        var y:Number = DisplayObject(items[0]).y;
        for each(var d:* in items)
        {
            if(want)
            {
                mhBigApply(d);
            }
            else
            {
                mhBigUndo(d);
            }
        }
        for each(var e:* in items)
        {
            e.y = y;
            y += mhOptPitch(e);
        }
        mhBigOf[list] = want;
        try
        {
            win.dRun = list.height - win.bg2.cntMask.height + 5;
        }
        catch(err:Error)
        {
            mvsNote("optRun",err);
        }
        mhOptMark(win,list,want);
    }
    private static function mhOptMark(win:*, list:DisplayObjectContainer, want:Boolean) : void
    {
        var h:* = null;
        var over:Boolean = false;
        try
        {
            h = win.bg2.SBar.h;
            over = list.height > win.bg2.cntMask.height + 2;
        }
        catch(e:Error)
        {
            mvsNote("optMark",e);
            return;
        }
        if(h == null)
        {
            return;
        }
        if(want && over)
        {
            if(!h.hasEventListener(MouseEvent.MOUSE_DOWN))
            {
                h.addEventListener(MouseEvent.MOUSE_DOWN,mhOptScrollMark,false,0,true);
                mhOptMarked[h] = true;
            }
        }
        else if(mhOptMarked[h] === true)
        {
            h.removeEventListener(MouseEvent.MOUSE_DOWN,mhOptScrollMark);
            delete mhOptMarked[h];
        }
    }
    private static function mhOptScrollMark(e:MouseEvent) : void
    {
        e.updateAfterEvent();
    }
    private static function mhBigApply(d:*) : void
    {
        if(mhBigRow[d] != null)
        {
            return;
        }
        var saved:Object = {
            "sx":d.scaleX,
            "sy":d.scaleY,
            "kids":[],
            "name":null
        };
        mhBigRow[d] = saved;
        if(mhIsHeader(d))
        {
            d.scaleX = d.scaleY = MH_HEAD_K;
            return;
        }
        var row:DisplayObjectContainer = d as DisplayObjectContainer;
        if(row == null)
        {
            return;
        }
        var name:TextField = null;
        try
        {
            name = d.txtName as TextField;
        }
        catch(en:Error)
        {
            mvsNote("optName",en);
        }
        var tag:DisplayObject = mhOptTagOf[d] as DisplayObject;
        var help:DisplayObject = mhOptHelpOf[d] as DisplayObject;
        var grow:Number = MH_ROW_H * (MH_ROW_K - 1);
        var right:Number = 288;
        var c:DisplayObject;
        var i:int = 0;
        while(i < row.numChildren)
        {
            c = row.getChildAt(i);
            saved.kids.push({
                "o":c,
                "x":c.x,
                "y":c.y,
                "sx":c.scaleX,
                "sy":c.scaleY
            });
            i++;
        }
        for each(var k:Object in saved.kids)
        {
            c = k.o as DisplayObject;
            if(c == name || c == tag || c == help)
            {
                continue;
            }
            if(c is TextField)
            {
                c.y = k.y + grow / 2;
                continue;
            }
            var b:Rectangle = c.getBounds(row);
            if(b.width >= 150)
            {
                c.scaleY = k.sy * MH_ROW_K;
                c.y = k.y * MH_ROW_K;
                continue;
            }
            var cx:Number = b.x + b.width / 2;
            var cy:Number = b.y + b.height / 2;
            c.scaleX = k.sx * MH_PILL_K;
            c.scaleY = k.sy * MH_PILL_K;
            var nb:Rectangle = c.getBounds(row);
            if(cx > 144)
            {
                c.x += b.right - nb.right;
                if(c.visible)
                {
                    right = Math.min(right,nb.x + (b.right - nb.right));
                }
            }
            else
            {
                c.x += b.x - nb.x;
            }
            c.y += cy * MH_ROW_K - (nb.y + nb.height / 2);
        }
        if(name == null)
        {
            return;
        }
        var size:Number = Number(name.defaultTextFormat.size) > 0 ? Number(name.defaultTextFormat.size) : 12;
        saved.name = {
            "size":size,
            "x":name.x,
            "y":name.y,
            "w":name.width,
            "h":name.height,
            "wrap":name.wordWrap,
            "multi":name.multiline,
            "auto":name.autoSize
        };
        mhTfSize(name,Math.round(size * MH_FONT_K));
        name.wordWrap = true;
        name.multiline = true;
        name.autoSize = TextFieldAutoSize.LEFT;
        name.width = Math.max(60,right - 6 - name.x);
        var block:Number = name.height;
        if(tag != null)
        {
            tag.scaleX = tag.scaleY = MH_PILL_K;
            block += 2 + tag.height;
        }
        name.y = Math.round((MH_ROW_H * MH_ROW_K - block) / 2);
        if(tag != null)
        {
            tag.x = Math.round(name.x + 2);
            tag.y = Math.round(name.y + name.height + 2);
            if(help != null)
            {
                help.scaleX = help.scaleY = MH_PILL_K;
                help.x = Math.round(tag.x + tag.width + 10);
                help.y = Math.round(tag.y + tag.height / 2 - 7.5 * MH_PILL_K);
            }
        }
    }
    private static function mhBigUndo(d:*) : void
    {
        var saved:Object = mhBigRow[d];
        if(saved == null)
        {
            return;
        }
        delete mhBigRow[d];
        d.scaleX = saved.sx;
        d.scaleY = saved.sy;
        var name:TextField = null;
        var nm:Object = saved.name;
        if(nm != null)
        {
            try
            {
                name = d.txtName as TextField;
            }
            catch(en:Error)
            {
                mvsNote("optUndoName",en);
            }
            if(name != null)
            {
                mhTfSize(name,nm.size);
                name.autoSize = nm.auto;
                name.wordWrap = nm.wrap;
                name.multiline = nm.multi;
                name.width = nm.w;
                name.height = nm.h;
                name.x = nm.x;
                name.y = nm.y;
            }
        }
        for each(var k:Object in saved.kids)
        {
            if(k.o == name)
            {
                continue;
            }
            k.o.x = k.x;
            k.o.y = k.y;
            k.o.scaleX = k.sx;
            k.o.scaleY = k.sy;
        }
    }
    private static function bagFrame(game:*) : void
    {
        var want:Boolean = mhOn && mvsOpt(game,"mvsBagUi");
        if(want)
        {
            var popup:DisplayObjectContainer = null;
            try
            {
                popup = game.ui.mcPopup as DisplayObjectContainer;
            }
            catch(e:Error)
            {
                popup = null;
            }
            if(popup == null || !popup.visible || popup.numChildren == 0)
            {
                return;
            }
            var found:Array = [];
            bagFind(popup,0,found);
            for each(var f:* in found)
            {
                bagApply(f as DisplayObjectContainer);
            }
            return;
        }
        var keys:Array = [];
        for(var k:* in bagDone)
        {
            keys.push(k);
        }
        for each(var kf:* in keys)
        {
            bagUndo(kf);
        }
    }
    private static function bagFind(c:DisplayObjectContainer, depth:int, out:Array) : void
    {
        var i:int = 0;
        while(i < c.numChildren)
        {
            var d:DisplayObjectContainer = c.getChildAt(i) as DisplayObjectContainer;
            if(d != null)
            {
                if(getQualifiedClassName(d) == "LPFFrameInvAQ")
                {
                    out.push(d);
                }
                else if(depth < 5)
                {
                    bagFind(d,depth + 1,out);
                }
            }
            i++;
        }
    }
    private static function bagApply(frame:DisplayObjectContainer) : void
    {
        if(frame == null)
        {
            return;
        }
        var s:Object = bagDone[frame];
        if(s == null)
        {
            s = bagParts(frame);
            if(s == null)
            {
                return;
            }
            bagDone[frame] = s;
        }
        bagLayout(s,true);
    }
    private static function bagUndo(frame:*) : void
    {
        var s:Object = bagDone[frame];
        if(s == null)
        {
            return;
        }
        delete bagDone[frame];
        bagLayout(s,false);
    }
    private static function bagParts(frame:DisplayObjectContainer) : Object
    {
        var tf:TextField = tiFindSearch(frame,0);
        if(tf == null || tf.parent == null || tf.parent.parent != frame)
        {
            return null;
        }
        var box:Sprite = tf.parent as Sprite;
        if(box == null)
        {
            return null;
        }
        var s:Object = {
            "box":box,
            "tf":tf,
            "ph":null,
            "clr":null,
            "tabs":null,
            "keys":[],
            "w":288,
            "on":null
        };
        try
        {
            if(Number(frame["w"]) > 60)
            {
                s.w = Number(frame["w"]) - 28;
            }
        }
        catch(ew:Error)
        {
            mvsNote("bagW",ew);
        }
        var c:DisplayObject;
        var i:int = 0;
        while(i < box.numChildren)
        {
            c = box.getChildAt(i);
            if(c != tf)
            {
                if(c is TextField)
                {
                    s.ph = c;
                }
                else if(c is Sprite && Sprite(c).buttonMode)
                {
                    s.clr = c;
                }
            }
            i++;
        }
        i = 0;
        while(i < frame.numChildren)
        {
            var sp:Sprite = frame.getChildAt(i) as Sprite;
            if(sp != null && sp != box && sp.y < 100)
            {
                if(sp.scrollRect != null && sp.numChildren > 0 && sp.getChildAt(0).name == "0")
                {
                    s.tabs = sp;
                }
                else if(sp.buttonMode && sp.numChildren == 1 && sp.getChildAt(0) is TextField && sp.width < 30)
                {
                    var letter:String = TextField(sp.getChildAt(0)).text;
                    if(letter == "Q" || letter == "E")
                    {
                        s.keys.push(sp);
                    }
                }
            }
            i++;
        }
        s.boxY = box.y;
        s.tfSize = Number(tf.defaultTextFormat.size) > 0 ? Number(tf.defaultTextFormat.size) : 12;
        s.tfY = tf.y;
        s.tfH = tf.height;
        s.tfW = tf.width;
        if(s.ph != null)
        {
            s.phSize = Number(TextField(s.ph).defaultTextFormat.size) > 0 ? Number(TextField(s.ph).defaultTextFormat.size) : 12;
            s.phY = s.ph.y;
        }
        if(s.clr != null)
        {
            s.clrX = s.clr.x;
            s.clrY = s.clr.y;
            s.clrSx = s.clr.scaleX;
            s.clrSy = s.clr.scaleY;
        }
        if(s.tabs != null)
        {
            s.tabX = s.tabs.x;
            s.tabY = s.tabs.y;
            s.tabS = s.tabs.scaleX;
            if(s.tabs.scrollRect != null)
            {
                s.rectW = s.tabs.scrollRect.width;
                s.gameX = s.tabs.scrollRect.x;
            }
        }
        s.frame = frame;
        s.listKids = new Dictionary(true);
        return s;
    }
    private static function bagLayout(s:Object, on:Boolean) : void
    {
        var box:Sprite = s.box;
        var tf:TextField = s.tf;
        var W:Number = s.w;
        var H:Number = on ? BAG_SEARCH_H : 24;
        var r:Number = H / 24;
        if(s.on !== on)
        {
            s.on = on;
            var g:Graphics = box.graphics;
            g.clear();
            g.lineStyle(1,3815994,1,true);
            g.beginFill(855309);
            g.drawRoundRect(0,0,W,H,12,12);
            g.endFill();
            var mx:Number = W - 14 * r;
            var my:Number = 11 * r;
            g.lineStyle(2,10066329,1,true);
            g.drawCircle(mx,my,5 * r);
            g.moveTo(mx + 3.5 * r,my + 3.5 * r);
            g.lineTo(mx + 6.5 * r,my + 6.5 * r);
            mhTfSize(tf,on ? BAG_FONT : Number(s.tfSize));
            if(s.ph != null)
            {
                mhTfSize(s.ph,on ? BAG_FONT : Number(s.phSize));
            }
        }
        box.y = on ? BAG_SEARCH_Y : Number(s.boxY);
        var cs:Number = (H - 4) / 20;
        if(s.clr != null)
        {
            s.clr.scaleX = on ? s.clrSx * cs : s.clrSx;
            s.clr.scaleY = on ? s.clrSy * cs : s.clrSy;
            s.clr.x = on ? W - 22 * cs - 2 : s.clrX;
            s.clr.y = on ? 2 : s.clrY;
        }
        if(on)
        {
            var th:Number = Math.round(BAG_FONT * 1.25) + 4;
            tf.height = th;
            tf.y = Math.round((H - th) / 2);
            tf.width = W - 8 - 22 * cs - 6;
            if(s.ph != null)
            {
                s.ph.y = Math.round((H - s.ph.height) / 2);
            }
        }
        else
        {
            tf.height = s.tfH;
            tf.y = s.tfY;
            tf.width = s.tfW;
            if(s.ph != null)
            {
                s.ph.y = s.phY;
            }
        }
        bagTabs(s,on);
        for each(var key:Sprite in s.keys)
        {
            key.visible = !on;
        }
        bagClearBtn(s,on,W,H);
    }
    private static function bagClearBtn(s:Object, on:Boolean, W:Number, H:Number) : void
    {
        var x:Sprite = s.xbtn as Sprite;
        var g:Graphics;
        var r:Number;
        var a:Number;
        if(!on)
        {
            if(x != null)
            {
                x.removeEventListener(Event.ENTER_FRAME,bagClearTick);
                if(x.parent != null)
                {
                    x.parent.removeChild(x);
                }
                s.xbtn = null;
            }
            return;
        }
        if(x == null)
        {
            x = new Sprite();
            x.name = "mvsSearchClear";
            x.buttonMode = true;
            x.useHandCursor = true;
            x.mouseChildren = false;
            x.addEventListener(MouseEvent.CLICK,bagClearClick,false,0,true);
            x.addEventListener(MouseEvent.MOUSE_DOWN,bagClearStop,false,0,true);
            x.addEventListener(Event.ENTER_FRAME,bagClearTick,false,0,true);
            bagClearOf[x] = s;
            s.xbtn = x;
        }
        r = Math.round((H - 6) / 2);
        a = r * 0.42;
        g = x.graphics;
        g.clear();
        g.beginFill(0,0);
        g.drawCircle(0,0,r + 8);
        g.endFill();
        g.lineStyle(2,0xD9A93A,1,true);
        g.beginFill(0xB3140E,1);
        g.drawCircle(0,0,r);
        g.endFill();
        g.lineStyle(3,0xFFFFFF,1,true);
        g.moveTo(-a,-a);
        g.lineTo(a,a);
        g.moveTo(a,-a);
        g.lineTo(-a,a);
        x.x = W - r - 4;
        x.y = H / 2;
        Sprite(s.box).addChild(x);
        x.visible = TextField(s.tf).length > 0;
    }
    private static function bagClearTick(e:Event) : void
    {
        var s:Object = bagClearOf[e.currentTarget];
        if(s != null && s.tf != null)
        {
            DisplayObject(e.currentTarget).visible = TextField(s.tf).length > 0;
        }
    }
    private static function bagClearStop(e:MouseEvent) : void
    {
        e.stopPropagation();
    }
    private static function bagClearClick(e:MouseEvent) : void
    {
        var s:Object = bagClearOf[e.currentTarget];
        var tf:TextField;
        e.stopPropagation();
        try
        {
            if(s == null || s.tf == null)
            {
                return;
            }
            tf = TextField(s.tf);
            tf.text = "";
            tf.dispatchEvent(new Event(Event.CHANGE));
            if(tf.stage != null)
            {
                tf.stage.focus = null;
            }
            DisplayObject(e.currentTarget).visible = false;
        }
        catch(err:Error)
        {
            mvsNote("bag clear",err);
        }
    }
    private static function bagTabs(s:Object, on:Boolean) : void
    {
        var t:Sprite = s.tabs;
        if(t == null)
        {
            return;
        }
        if(on)
        {
            if(s.hooked !== true)
            {
                s.hooked = true;
                bagTabOf[t] = s;
                t.addEventListener(Event.ENTER_FRAME,bagTabTick,false,0,true);
                t.addEventListener(MouseEvent.CLICK,bagTabClick,false,0,true);
                DisplayObjectContainer(s.frame).addEventListener(MouseEvent.MOUSE_DOWN,bagTabDown,true,0,true);
            }
            bagTabFit(s);
            bagListShift(s,true);
            return;
        }
        if(s.hooked === true)
        {
            s.hooked = false;
            delete bagTabOf[t];
            t.removeEventListener(Event.ENTER_FRAME,bagTabTick);
            t.removeEventListener(MouseEvent.CLICK,bagTabClick);
            DisplayObjectContainer(s.frame).removeEventListener(MouseEvent.MOUSE_DOWN,bagTabDown,true);
            if(bagDrag != null && bagDrag.s == s)
            {
                bagDragEnd();
            }
        }
        t.scaleX = t.scaleY = s.tabS;
        t.x = s.tabX;
        t.y = s.tabY;
        var rect:Rectangle = t.scrollRect;
        if(rect != null && s.rectW > 0)
        {
            rect.width = s.rectW;
            rect.x = Number(s.gameX) > 0 ? Number(s.gameX) : 0;
            t.scrollRect = rect;
        }
        s.ourW = undefined;
        bagListShift(s,false);
    }
    private static function bagTabMetrics(t:Sprite) : Object
    {
        var xs:Array = [];
        var ws:Array = [];
        var i:int = 0;
        while(i < t.numChildren)
        {
            var tab:DisplayObjectContainer = t.getChildByName(String(i)) as DisplayObjectContainer;
            if(tab == null)
            {
                break;
            }
            var w:Number = 0;
            var j:int = 0;
            while(j < tab.numChildren)
            {
                var lab:TextField = tab.getChildAt(j) as TextField;
                if(lab != null)
                {
                    w = int(lab.textWidth) + 16;
                    break;
                }
                j++;
            }
            if(w <= 0)
            {
                return null;
            }
            xs.push(tab.x);
            ws.push(w);
            i++;
        }
        var n:int = xs.length;
        if(n == 0)
        {
            return null;
        }
        var total:Number = xs[n - 1] + ws[n - 1];
        var span:Number = 0;
        var last:int = Math.min(BAG_TABS_SHOWN,n) - 1;
        var a:int = 0;
        while(a + last < n)
        {
            span = Math.max(span,xs[a + last] + ws[a + last] - xs[a]);
            a++;
        }
        return {
            "xs":xs,
            "ws":ws,
            "total":total,
            "span":span
        };
    }
    private static function bagTabFit(s:Object) : void
    {
        var t:Sprite = s.tabs;
        var rect:Rectangle = t.scrollRect;
        if(rect == null || t.stage == null)
        {
            return;
        }
        var m:Object = bagTabMetrics(t);
        if(m == null || m.span <= 0)
        {
            return;
        }
        s.metrics = m;
        if(s.scroll == null)
        {
            s.scroll = rect.x;
        }
        var maxS:Number = Math.max(0,m.total - m.span);
        s.scroll = Math.max(0,Math.min(maxS,Number(s.scroll)));
        if(rect.x != s.scroll || rect.width != m.span)
        {
            rect.x = s.scroll;
            rect.width = m.span;
            t.scrollRect = rect;
        }
        s.ourW = m.span;
        var k:Number = Number(s.w) / m.span;
        s.k = k;
        if(t.scaleX != k)
        {
            t.scaleX = t.scaleY = k;
        }
        t.x = s.box.x;
        t.y = BAG_TAB_TOP + rect.y * k;
    }
    private static function bagListShift(s:Object, on:Boolean) : void
    {
        var frame:DisplayObjectContainer = s.frame;
        var kids:Dictionary = s.listKids;
        var shift:Number = 0;
        if(on && Number(s.k) > 0)
        {
            shift = Math.max(0,Math.ceil(BAG_TAB_TOP + BAG_TAB_H * Number(s.k) + 2 - BAG_LIST_Y));
        }
        var f:Number = (BAG_LIST_H - shift) / BAG_LIST_H;
        var c:DisplayObject;
        var info:Object;
        if(shift <= 0)
        {
            var done:Array = [];
            for(var k:* in kids)
            {
                done.push(k);
            }
            for each(var kd:* in done)
            {
                info = kids[kd];
                c = kd as DisplayObject;
                c.y = info.y;
                c.scaleY = info.sy;
                delete kids[kd];
            }
            return;
        }
        var i:int = 0;
        while(i < frame.numChildren)
        {
            c = frame.getChildAt(i);
            info = kids[c];
            if(info == null)
            {
                if(c == s.tabs || c == s.box || Math.abs(c.y - BAG_LIST_Y) > 0.5)
                {
                    i++;
                    continue;
                }
                var sp:Sprite = c as Sprite;
                if(tiUiOn && sp != null && sp.name != TI_NAME && sp.x == 14 && sp.numChildren > 0 && sp.getChildAt(0) is Sprite)
                {
                    i++;
                    continue;
                }
                info = {
                    "y":c.y,
                    "sy":c.scaleY,
                    "ly":NaN,
                    "lsy":NaN
                };
                kids[c] = info;
            }
            else
            {
                if(!isNaN(info.ly) && Math.abs(c.y - info.ly) > 0.01)
                {
                    info.y = c.y;
                }
                if(!isNaN(info.lsy) && Math.abs(c.scaleY - info.lsy) > 0.0001)
                {
                    info.sy = c.scaleY;
                }
            }
            c.y = info.y + shift;
            if(c.height > 150 || info.tall === true)
            {
                info.tall = true;
                c.scaleY = info.sy * f;
            }
            info.ly = c.y;
            info.lsy = c.scaleY;
            i++;
        }
    }
    private static function bagTabTick(e:Event) : void
    {
        var s:Object = bagTabOf[e.currentTarget];
        if(s == null || s.on !== true)
        {
            return;
        }
        try
        {
            bagTabFit(s);
        }
        catch(err:Error)
        {
            mvsNote("bagTick",err);
        }
    }
    private static function bagTabClick(e:MouseEvent) : void
    {
        var s:Object = bagTabOf[e.currentTarget];
        if(s == null || s.metrics == null)
        {
            return;
        }
        var d:DisplayObject = e.target as DisplayObject;
        while(d != null && d.parent != e.currentTarget)
        {
            d = d.parent;
        }
        if(d == null)
        {
            return;
        }
        var idx:int = int(d.name);
        var m:Object = s.metrics;
        if(String(idx) != d.name || idx < 0 || idx >= m.xs.length)
        {
            return;
        }
        var x:Number = m.xs[idx];
        var w:Number = m.ws[idx];
        if(x < s.scroll)
        {
            s.scroll = x;
        }
        else if(x + w > Number(s.scroll) + m.span)
        {
            s.scroll = x + w - m.span;
        }
        bagTabFit(s);
    }
    private static function bagTabDown(e:MouseEvent) : void
    {
        var s:Object = bagDone[e.currentTarget];
        if(s == null || s.on !== true || s.tabs == null)
        {
            return;
        }
        var t:Sprite = s.tabs;
        var d:DisplayObject = e.target as DisplayObject;
        while(d != null && d != t && d != e.currentTarget)
        {
            d = d.parent;
        }
        if(d != t || t.stage == null)
        {
            return;
        }
        e.stopPropagation();
        bagDragEnd();
        var st:Stage = t.stage;
        bagDrag = {
            "s":s,
            "st":st,
            "x0":e.stageX,
            "p0":Number(s.scroll),
            "moved":false
        };
        st.addEventListener(MouseEvent.MOUSE_MOVE,bagTabMove,false,0,true);
        st.addEventListener(MouseEvent.MOUSE_UP,bagTabUp,false,0,true);
    }
    private static function bagTabMove(e:MouseEvent) : void
    {
        var d:Object = bagDrag;
        if(d == null)
        {
            return;
        }
        var dx:Number = Number(d.x0) - e.stageX;
        if(d.moved !== true)
        {
            if(Math.abs(dx) < BAG_DRAG_MIN)
            {
                return;
            }
            d.moved = true;
        }
        try
        {
            var a:Number = Sprite(d.s.tabs).transform.concatenatedMatrix.a;
            if(a > 0)
            {
                d.s.scroll = Number(d.p0) + dx / a;
                bagTabFit(d.s);
            }
        }
        catch(err:Error)
        {
            mvsNote("bagDrag",err);
        }
    }
    private static function bagTabUp(e:MouseEvent) : void
    {
        var d:Object = bagDrag;
        bagDragEnd();
        if(d == null || d.moved !== true)
        {
            return;
        }
        bagEatEnd(null);
        bagEatStage = d.st;
        bagEatStage.addEventListener(MouseEvent.CLICK,bagEatClick,true,int.MAX_VALUE,true);
        bagEatStage.addEventListener(Event.ENTER_FRAME,bagEatEnd,false,0,true);
    }
    private static function bagEatClick(e:MouseEvent) : void
    {
        e.stopImmediatePropagation();
        bagEatEnd(null);
    }
    private static function bagEatEnd(e:Event) : void
    {
        if(bagEatStage == null)
        {
            return;
        }
        bagEatStage.removeEventListener(MouseEvent.CLICK,bagEatClick,true);
        bagEatStage.removeEventListener(Event.ENTER_FRAME,bagEatEnd);
        bagEatStage = null;
    }
    private static function bagDragEnd() : void
    {
        var d:Object = bagDrag;
        bagDrag = null;
        if(d == null || d.st == null)
        {
            return;
        }
        Stage(d.st).removeEventListener(MouseEvent.MOUSE_MOVE,bagTabMove);
        Stage(d.st).removeEventListener(MouseEvent.MOUSE_UP,bagTabUp);
    }
    public static function padTargets() : String
    {
       var game:*;
       var p:*;
       var o:*;
       var ms:DisplayObjectContainer;
       var gm:*;
       var i:int;
       var out:Array = [];
       var roots:Array = [];
       var ui:DisplayObjectContainer = null;
       var kid:DisplayObject = null;
       var box:Rectangle = null;
       var pass:int = 0;
       var before:int = 0;
       padRoots = null;
       try
       {
          game = Main.instance.getGame();
          if(game == null || game.ui == null)
          {
             return "";
          }
          p = game.ui.mcPopup;
          if(p != null && p.visible && p.stage != null && p.currentFrame != 1 && p.currentLabel != null && p.currentLabel != "Init" && p.currentLabel != "House")
          {
             roots.push(p);
          }
          o = game.mcO;
          if(o != null && o.visible && o.stage != null)
          {
             roots.push(o);
          }
          gm = game.mcGameMenu;
          if(gm != null && gm.visible && gm.stage != null && gm.currentLabel == "Open")
          {
             roots.push(gm);
          }
          ms = game.ui.ModalStack as DisplayObjectContainer;
          if(ms != null && ms.visible && ms.stage != null)
          {
             i = 0;
             while(i < ms.numChildren)
             {
                if(ms.getChildAt(i).visible)
                {
                   roots.push(ms.getChildAt(i));
                }
                i++;
             }
          }
          if(qpRoot != null && qpRoot.stage != null && qpRoot.visible)
          {
             roots.push(qpRoot);
          }
          i = 0;
          while(i < roots.length)
          {
             padCollect(roots[i] as DisplayObjectContainer,out,0,null);
             i++;
          }
          padRoots = roots;
          if(out.length == 0 && windowOpen() == "1")
          {
             pass = 0;
             while(pass < 3 && out.length == 0)
             {
                ui = (pass == 0 ? game.ui : (pass == 1 ? game : game.stage)) as DisplayObjectContainer;
                pass++;
                i = 0;
                while(ui != null && i < ui.numChildren)
                {
                   kid = ui.getChildAt(i);
                   i++;
                   if(kid == null || !kid.visible || kid == game || kid == game.ui || kid == game.world || kid == game.ui.mcInterface || kid == game.ui.mcPortrait || kid == game.ui.mcPortraitTarget || kid == game.ui.ModalStack)
                   {
                      continue;
                   }
                   box = kid.getBounds(kid.stage);
                   if(box.width * box.height > 120000)
                   {
                      before = out.length;
                      padCollect(kid as DisplayObjectContainer,out,0,null);
                      if(out.length > before)
                      {
                         roots.push(kid);
                      }
                   }
                }
             }
          }
       }
       catch(e:Error)
       {
          mvsNote("padTargets",e);
       }
       return out.join(";");
    }
    private static var padObjs:Array = null;
    private static var padRoots:Array = null;
    private static function padPick(x:Number, y:Number) : DisplayObject
    {
       var r:Rectangle = null;
       var d:DisplayObject = null;
       var i:int = 0;
       padObjs = [];
       padTargets();
       i = padObjs.length - 1;
       while(i >= 0)
       {
          d = padObjs[i] as DisplayObject;
          i--;
          if(d == null || d.stage == null)
          {
             continue;
          }
          r = d.getBounds(d.stage);
          if(r.contains(x,y))
          {
             padObjs = null;
             return d;
          }
       }
       padObjs = null;
       return null;
    }
    public static function padClick(x:Number, y:Number) : String
    {
       var d:DisplayObject = null;
       var p:Point = null;
       try
       {
          d = padPick(x,y);
          if(d == null)
          {
             return "0";
          }
          p = d.globalToLocal(new Point(x,y));
          d.dispatchEvent(new MouseEvent(MouseEvent.MOUSE_OVER,true,false,p.x,p.y));
          d.dispatchEvent(new MouseEvent(MouseEvent.MOUSE_DOWN,true,false,p.x,p.y,null,false,false,false,true));
          d.dispatchEvent(new MouseEvent(MouseEvent.MOUSE_UP,true,false,p.x,p.y));
          d.dispatchEvent(new MouseEvent(MouseEvent.CLICK,true,false,p.x,p.y));
          return "1";
       }
       catch(e:Error)
       {
          mvsNote("padClick",e);
       }
       return "0";
    }
    public static function padTap(x:Number, y:Number) : String
    {
       var d:DisplayObject = null;
       var o:DisplayObject = null;
       var io:InteractiveObject = null;
       var sp:Sprite = null;
       var list:Array = null;
       var p:Point = null;
       var game:* = undefined;
       var i:int = 0;
       try
       {
          d = padPick(x,y);
          if(d == null)
          {
             game = Main.instance.getGame();
             d = padHit(game.stage as DisplayObjectContainer,x,y,0);
          }
          if(d == null)
          {
             return "0";
          }
          p = d.globalToLocal(new Point(x,y));
          d.dispatchEvent(new MouseEvent(MouseEvent.MOUSE_OVER,true,false,p.x,p.y));
          d.dispatchEvent(new MouseEvent(MouseEvent.MOUSE_DOWN,true,false,p.x,p.y,null,false,false,false,true));
          d.dispatchEvent(new MouseEvent(MouseEvent.MOUSE_UP,true,false,p.x,p.y));
          d.dispatchEvent(new MouseEvent(MouseEvent.CLICK,true,false,p.x,p.y));
          return "1";
       }
       catch(e:Error)
       {
          mvsNote("padTap",e);
       }
       return "0";
    }
    private static function padHit(c:DisplayObjectContainer, x:Number, y:Number, depth:int) : DisplayObject
    {
       var d:DisplayObject = null;
       var io:InteractiveObject = null;
       var sp:Sprite = null;
       var cc:DisplayObjectContainer = null;
       var r:DisplayObject = null;
       var i:int = 0;
       if(c == null || depth > 24)
       {
          return null;
       }
       i = c.numChildren - 1;
       while(i >= 0)
       {
          d = c.getChildAt(i);
          i--;
          if(d == null || !d.visible)
          {
             continue;
          }
          io = d as InteractiveObject;
          if(io == null || !d.hitTestPoint(x,y,true))
          {
             continue;
          }
          cc = d as DisplayObjectContainer;
          if(cc != null && cc.mouseChildren)
          {
             r = padHit(cc,x,y,depth + 1);
             if(r != null)
             {
                return r;
             }
          }
          sp = d as Sprite;
          if(io.mouseEnabled && (d is SimpleButton || sp != null && sp.buttonMode || io.hasEventListener(MouseEvent.CLICK) || io.hasEventListener(MouseEvent.MOUSE_DOWN) || io.hasEventListener(MouseEvent.MOUSE_UP)))
          {
             return d;
          }
       }
       return null;
    }
    private static function padText(c:DisplayObjectContainer, depth:int) : String
    {
       var d:DisplayObject = null;
       var tf:TextField = null;
       var t:String = null;
       var i:int = 0;
       if(c == null || depth > 3)
       {
          return "";
       }
       while(i < c.numChildren)
       {
          d = c.getChildAt(i);
          i++;
          tf = d as TextField;
          if(tf != null)
          {
             t = String(tf.text).replace(/^\s+|\s+$/g,"").toLowerCase();
             if(t.length > 0)
             {
                return t;
             }
          }
          else if(d is DisplayObjectContainer)
          {
             t = padText(d as DisplayObjectContainer,depth + 1);
             if(t.length > 0)
             {
                return t;
             }
          }
       }
       return "";
    }
    private static function padFindLabel(c:DisplayObjectContainer, label:String, hiddenOk:Boolean, depth:int) : DisplayObject
    {
       var d:DisplayObject = null;
       var io:InteractiveObject = null;
       var sp:Sprite = null;
       var cc:DisplayObjectContainer = null;
       var r:DisplayObject = null;
       var t:String = null;
       var i:int = 0;
       if(c == null || depth > 18)
       {
          return null;
       }
       i = c.numChildren - 1;
       while(i >= 0)
       {
          d = c.getChildAt(i);
          i--;
          io = d as InteractiveObject;
          if(io == null || !d.visible && !hiddenOk)
          {
             continue;
          }
          cc = d as DisplayObjectContainer;
          sp = d as Sprite;
          if(d.width < 300 && d.height < 120 && (d is SimpleButton || sp != null && sp.buttonMode || io.hasEventListener(MouseEvent.CLICK) || io.hasEventListener(MouseEvent.MOUSE_DOWN) || io.hasEventListener(MouseEvent.MOUSE_UP)))
          {
             t = padText(cc,0);
             if(t.length == 0 && d.parent != null && d.parent.width < 300 && d.parent.height < 120)
             {
                t = padText(d.parent,0);
             }
             if(t == label)
             {
                return d;
             }
          }
          if(cc != null && d.visible)
          {
             r = padFindLabel(cc,label,hiddenOk,depth + 1);
             if(r != null)
             {
                return r;
             }
          }
       }
       return null;
    }
    public static function padLabel(label:String) : String
    {
       var d:DisplayObject = null;
       var roots:Array = null;
       var i:int = 0;
       try
       {
          padTargets();
          roots = padRoots;
          padRoots = null;
          label = String(label).toLowerCase();
          while(roots != null && i < roots.length && d == null)
          {
             d = padFindLabel(roots[i] as DisplayObjectContainer,label,label.length == 1,0);
             i++;
          }
          if(d == null)
          {
             return "0";
          }
          d.dispatchEvent(new MouseEvent(MouseEvent.MOUSE_DOWN,true,false,2,2,null,false,false,false,true));
          d.dispatchEvent(new MouseEvent(MouseEvent.MOUSE_UP,true,false,2,2));
          d.dispatchEvent(new MouseEvent(MouseEvent.CLICK,true,false,2,2));
          return "1";
       }
       catch(e:Error)
       {
          mvsNote("padLabel",e);
       }
       return "0";
    }
    private static function padLiveMon(w:*, t:*) : Boolean
    {
       var list:Array = null;
       if(t == null || t.pMC == null || t.dataLeaf == null || !(t.dataLeaf.intHP > 0) || t.dataLeaf.intState == 0)
       {
          return false;
       }
       list = w.getMonstersByCell(w.strFrame);
       return list != null && list.indexOf(t) >= 0;
    }
    public static function padState() : String
    {
       var game:* = undefined;
       var t:Boolean = false;
       try
       {
          game = Main.instance.getGame();
          t = game != null && game.world != null && game.world.myAvatar != null && padLiveMon(game.world,game.world.myAvatar.target);
       }
       catch(e:Error)
       {
          t = false;
       }
       return windowOpen() + (t ? "1" : "0");
    }
    public static function padCombat(op:int) : String
    {
       var game:* = undefined;
       var w:* = undefined;
       var me:* = undefined;
       var m:* = undefined;
       var best:* = null;
       var act:* = undefined;
       var list:Array = null;
       var dx:Number = NaN;
       var dy:Number = NaN;
       var bd:Number = Number.MAX_VALUE;
       try
       {
          game = Main.instance.getGame();
          if(game == null || game.world == null || game.world.myAvatar == null || game.world.myAvatar.pMC == null)
          {
             return "0";
          }
          w = game.world;
          me = w.myAvatar;
          if(!padLiveMon(w,me.target))
          {
             list = w.getMonstersByCell(w.strFrame);
             for each(m in list)
             {
                if(m != null && m.pMC != null && m.dataLeaf != null && m.dataLeaf.intHP > 0 && m.dataLeaf.intState != 0)
                {
                   dx = Number(m.pMC.x) - Number(me.pMC.x);
                   dy = Number(m.pMC.y) - Number(me.pMC.y);
                   if(dx * dx + dy * dy < bd)
                   {
                      bd = dx * dx + dy * dy;
                      best = m;
                   }
                }
             }
             if(best == null)
             {
                return "0";
             }
             w.setTarget(best);
             if(op == 1)
             {
                return "1";
             }
          }
          w.approachTarget();
          return "1";
       }
       catch(e:Error)
       {
          mvsNote("padCombat",e);
       }
       return "0";
    }
    public static function padSkill(slot:int) : Boolean
    {
       var game:* = undefined;
       var w:* = undefined;
       var act:* = undefined;
       try
       {
          game = Main.instance.getGame();
          if(game == null || game.world == null || game.world.myAvatar == null || slot < 0 || slot > 5)
          {
             return false;
          }
          w = game.world;
          if(slot == 0)
          {
             if(w.myAvatar.target == null)
             {
                return false;
             }
             w.approachTarget();
             return true;
          }
          act = w.actions != null && w.actions.active != null ? w.actions.active[slot] : null;
          if(act == null)
          {
             return false;
          }
          w.testAction(act);
          return true;
       }
       catch(e:Error)
       {
          mvsNote("padSkill",e);
       }
       return false;
    }
    public static function padWheel(x:Number, y:Number, lines:int) : String
    {
       var d:DisplayObject = null;
       var p:Point = null;
       try
       {
          d = padPick(x,y);
          if(d == null)
          {
             return "0";
          }
          p = d.globalToLocal(new Point(x,y));
          d.dispatchEvent(new MouseEvent(MouseEvent.MOUSE_WHEEL,true,false,p.x,p.y,null,false,false,false,false,-lines));
          return "1";
       }
       catch(e:Error)
       {
          mvsNote("padWheel",e);
       }
       return "0";
    }
    private static function padCollect(c:DisplayObjectContainer, out:Array, depth:int, clip:Rectangle) : void
    {
       var d:DisplayObject = null;
       var io:InteractiveObject = null;
       var sp:Sprite = null;
       var cc:DisplayObjectContainer = null;
       var r:Rectangle = null;
       var inner:Rectangle = null;
       var nm:String = null;
       var hit:Boolean = false;
       var mx:Number = NaN;
       var my:Number = NaN;
       var i:int = 0;
       var before:int = 0;
       if(c == null || c.stage == null || depth > 18 || out.length >= 160)
       {
          return;
       }
       while(i < c.numChildren)
       {
          d = c.getChildAt(i);
          i++;
          if(d == null || !d.visible || d.alpha < 0.05)
          {
             continue;
          }
          io = d as InteractiveObject;
          if(io == null)
          {
             continue;
          }
          hit = false;
          if(io.mouseEnabled)
          {
             sp = d as Sprite;
             if(d is SimpleButton)
             {
                hit = true;
             }
             else if(io.hasEventListener(MouseEvent.CLICK) || io.hasEventListener(MouseEvent.MOUSE_DOWN) || io.hasEventListener(MouseEvent.MOUSE_UP))
             {
                hit = true;
             }
             else if(sp != null && sp.buttonMode)
             {
                hit = true;
             }
          }
          if(hit)
          {
             r = d.getBounds(d.stage);
             mx = r.x + r.width / 2;
             my = r.y + r.height / 2;
             if(r.width >= 10 && r.height >= 10 && r.width * r.height < 200000 && mx > 2 && my > 2 && mx < 958 && my < 548 && (clip == null || clip.contains(mx,my)))
             {
                cc = d as DisplayObjectContainer;
                before = out.length;
                if(cc != null && cc.mouseChildren && (r.width * r.height > 40000 || r.width > 320 && r.width > r.height * 6))
                {
                   padCollect(cc,out,depth + 1,clip);
                }
                if(out.length == before)
                {
                   nm = String(d.name).toLowerCase();
                   if(padObjs != null)
                   {
                      padObjs.push(d);
                   }
                   out.push(int(r.x) + "," + int(r.y) + "," + int(r.width) + "," + int(r.height) + "," + (nm.indexOf("close") >= 0 ? 1 : 0));
                }
                continue;
             }
          }
          cc = d as DisplayObjectContainer;
          if(cc != null && cc.mouseChildren)
          {
             inner = clip;
             if(cc.mask != null && cc.mask.stage != null)
             {
                inner = cc.mask.getBounds(cc.stage);
                if(clip != null)
                {
                   inner = inner.intersection(clip);
                }
             }
             padCollect(cc,out,depth + 1,inner);
          }
       }
    }
    public static function windowOpen() : String
    {
        try
        {
            if(qpRoot != null && qpRoot.stage != null && qpRoot.visible)
            {
                return "1";
            }
            var game:* = Main.instance.getGame();
            if(game == null || game.ui == null)
            {
                return "0";
            }
            var p:* = game.ui.mcPopup;
            if(p != null && p.visible && p.stage != null && p.currentFrame != 1 && p.currentLabel != null && p.currentLabel != "Init" && p.currentLabel != "House")
            {
                return "1";
            }
            var o:* = game.mcO;
            if(o != null && o.visible && o.stage != null)
            {
                return "1";
            }
            var ms:DisplayObjectContainer = game.ui.ModalStack as DisplayObjectContainer;
            if(ms != null && ms.visible)
            {
                var i:int = 0;
                while(i < ms.numChildren)
                {
                    if(ms.getChildAt(i).visible)
                    {
                        return "1";
                    }
                    i++;
                }
            }
            var gm:* = game.mcGameMenu;
            if(gm != null && gm.visible && gm.stage != null && gm.currentLabel == "Open")
            {
                return "1";
            }
        }
        catch(e:Error)
        {
            mvsNote("windowOpen",e);
        }
        return "0";
    }
    private static function questFrame(game:*) : void
    {
        var want:Boolean = mhOn && mvsOpt(game,"mvsQuestUi");
        var stack:DisplayObjectContainer = null;
        var q:* = null;
        var i:int = 0;
        var k:*;
        try
        {
            stack = game.ui.ModalStack as DisplayObjectContainer;
        }
        catch(e0:Error)
        {
            stack = null;
        }
        if(stack != null && stack != qpStack)
        {
            if(qpStack != null)
            {
                qpStack.removeEventListener(Event.ADDED,qpStackAdded);
            }
            qpStack = stack;
            qpStack.addEventListener(Event.ADDED,qpStackAdded,false,0,true);
        }
        if(stack != null)
        {
            while(i < stack.numChildren)
            {
                if(getQualifiedClassName(stack.getChildAt(i)) == "QFrameMC")
                {
                    q = stack.getChildAt(i);
                    break;
                }
                i++;
            }
        }
        if(want)
        {
            qpTrack(game);
        }
        if(want && q == null && qpRoot != null && qpRoot.parent != null && getTimer() < qpReloadT)
        {
            qpReloadT = 0;
            try
            {
                qpKeepT = getTimer() + 6000;
                game.world.showQuests("","l");
                return;
            }
            catch(eR:Error)
            {
                qpNote("reopen",eR);
            }
        }
        if(!want || q == null || qpFailed[q] === true)
        {
            if(qpRoot != null)
            {
                qpClose();
            }
            if(!want)
            {
                for(k in qpHid)
                {
                    try
                    {
                        if(k.parent != null)
                        {
                            k.visible = true;
                        }
                    }
                    catch(e1:Error)
                    {
                        qpNote("restore",e1);
                    }
                }
                qpHid = new Dictionary(true);
            }
            return;
        }
        if(q.visible)
        {
            q.visible = false;
        }
        qpHid[q] = true;
        if(qpRoot == null || qpRoot.parent == null || qpFrameMc != q)
        {
            qpOpen(game,q);
            return;
        }
        if(qpLoadAt > 0 && !qpLoadGone && getTimer() - qpLoadAt > 8000)
       {
          qpLoadGone = true;
          qpRefreshList(game);
       }
       qpPoll(game,false);
    }
    private static function qpStackAdded(e:Event) : void
    {
        var d:DisplayObject;
        var game:*;
        try
        {
            d = e.target as DisplayObject;
            if(d == null || qpStack == null || d.parent != qpStack || getQualifiedClassName(d) != "QFrameMC")
            {
                return;
            }
            game = Main.instance.getGame();
            if(game != null && mhOn && mvsOpt(game,"mvsQuestUi"))
            {
                d.visible = false;
                qpHid[d] = true;
                qpTrack(game);
            }
        }
        catch(err:Error)
        {
            qpNote("added",err);
        }
    }
    private static function qpNote(where:String, e:Error) : void
    {
        var key:String = where + "|" + (e != null ? e.errorID + ":" + e.message : "null");
        if(key == qpNoteKey)
        {
            qpNoteRepeat++;
            return;
        }
        qpNoteKey = key;
        mvsNote("quest " + where,e);
        qpErr = mvsLastErr;
    }
    private static function qpClass(name:String) : *
    {
        return Main.instance.getGame().loaderInfo.applicationDomain.getDefinition(name);
    }
    private static function qpArt() : *
    {
        if(qpMail === undefined)
        {
            qpMail = null;
            try
            {
                qpMail = qpClass("liteAssets.draw.MailArt");
            }
            catch(e:Error)
            {
                qpNote("MailArt",e);
                qpMail = null;
            }
        }
        return qpMail;
    }
    private static function qpTf(text:String, size:int, color:uint, bold:Boolean, width:Number = 0) : TextField
    {
        var tf:TextField = null;
        var art:* = qpArt();
        if(art != null)
        {
            try
            {
                tf = art.tf(size,color,bold) as TextField;
            }
            catch(e:Error)
            {
                qpNote("tf",e);
                tf = null;
            }
        }
        if(tf == null)
        {
            tf = mhText("",size,color,bold);
            tf.mouseEnabled = false;
        }
        if(width > 0)
        {
            tf.wordWrap = true;
            tf.multiline = true;
            tf.width = width;
        }
        tf.text = text;
        if(art != null)
        {
            try
            {
                art.cover(tf);
            }
            catch(e2:Error)
            {
                qpNote("cover",e2);
            }
        }
        return tf;
    }
    private static function qpFit(tf:TextField, w:Number) : void
    {
        var art:* = qpArt();
        var s:String;
        if(tf.textWidth <= w)
        {
            return;
        }
        if(art != null)
        {
            try
            {
                art.fit(tf,w);
                return;
            }
            catch(e:Error)
            {
                qpNote("fit",e);
            }
        }
        s = tf.text;
        while(s.length > 1 && tf.textWidth > w)
        {
            s = s.substr(0,s.length - 1);
            tf.text = s + "...";
        }
    }
    private static function qpOpen(game:*, q:*) : void
    {
        var ui:DisplayObjectContainer;
        var at:int;
        var keep:Boolean = getTimer() < qpKeepT;
        var keepSel:String = qpSel;
        if(qpListBox != null)
        {
            qpScrollMem[qpViewKey()] = qpListBox.y;
        }
        qpClose();
        try
        {
            ui = game.ui as DisplayObjectContainer;
            qpFrameMc = q;
            qpSel = "";
            qpDetFor = "";
            qpChoice = -1;
            qpSig = "";
            qpWait = 0;
            qpRoot = new Sprite();
            qpRoot.name = "mvsQuestPanel";
            qpPlace(game,ui);
            qpChrome();
            qpPlaqueDraw(300);
            qpGiverBadge(game,q);
            qpEnter(game,q,keep,keepSel);
            qpBody();
            if(keep && qpScrollMem[qpViewKey()] != null)
            {
                qpListBox.y = Number(qpScrollMem[qpViewKey()]);
            }
            at = qpStack != null && qpStack.parent == ui ? ui.getChildIndex(qpStack) + 1 : ui.numChildren;
            ui.addChildAt(qpRoot,at);
            if(qpBg != null)
            {
                qpCloseHit(qpBg.btnClose as DisplayObject,qpRoot,qpCloseClick);
            }
            qpRoot.addEventListener(Event.ENTER_FRAME,qpTick,false,0,true);
            qpPoll(game,true);
        }
        catch(e:Error)
        {
            qpNote("open",e);
            qpFailed[q] = true;
            qpClose();
            try
            {
                q.visible = true;
            }
            catch(e2:Error)
            {
                qpNote("open restore",e2);
            }
        }
    }
    private static function qpPlace(game:*, ui:DisplayObjectContainer) : void
    {
        var tl:Point = ui.globalToLocal(new Point(0,0));
        var br:Point = ui.globalToLocal(new Point(MH_STAGE_W,550));
        var sw:Number = br.x - tl.x;
        var top:Number = tl.y + 3;
        var bottom:Number = br.y - 58;
        var r:Rectangle;
        var d:DisplayObject;
        var n:String;
        var frameTop:Number;
        for each(n in ["actBar","mcMenu"])
        {
            try
            {
                d = game.ui.mcInterface[n] as DisplayObject;
                if(d != null && d.visible && d.stage != null)
                {
                    r = d.getBounds(ui);
                    if(r.height > 0 && r.top < bottom)
                    {
                        bottom = Math.max(r.top,tl.y + 400);
                    }
                }
            }
            catch(e2:Error)
            {
                qpNote("place " + n,e2);
            }
        }
        qpW = Math.round(Math.min(900,sw - 64));
        frameTop = top + 20;
        qpH = Math.round(bottom - 6 - frameTop);
        if(qpH < 300)
        {
            qpH = 300;
            frameTop = Math.max(tl.y + 4,bottom - 6 - qpH);
        }
        qpRoot.x = Math.round(tl.x + (sw - qpW) / 2);
        qpRoot.y = Math.round(frameTop);
        qpListW = Math.round(qpW * 0.33);
        qpListH = qpH - QP_TOP - 14;
        qpDetX = 16 + qpListW + 18;
        qpDetW = qpW - qpDetX - 16;
        qpDetH = qpListH - 52;
    }
    private static function qpChrome() : void
    {
        var cls:Class = null;
        var back:Sprite;
        var g:Graphics;
        var xb:Sprite;
        var xt:TextField;
        try
        {
            cls = qpClass("LPFPanelBg") as Class;
        }
        catch(e0:Error)
        {
            qpNote("LPFPanelBg",e0);
            cls = null;
        }
        if(cls != null)
        {
            try
            {
                qpBg = new cls();
                qpBg.frame.width = qpW;
                qpBg.frame.height = qpH;
                qpBg.bg.width = qpW - 12;
                qpBg.bg.height = qpH - 10;
                qpBg.btnClose.x = qpW - 31;
                qpBg.dragonRight.x = qpBg.frame.width + 21;
                qpTitleTf = qpBg.tTitle as TextField;
                qpRoot.addChild(qpBg);
                qpBg.cacheAsBitmap = true;
                qpBg.btnClose.addEventListener(MouseEvent.CLICK,qpCloseClick,false,0,true);
            }
            catch(e1:Error)
            {
                qpNote("chrome",e1);
                if(qpBg != null && qpBg.parent != null)
                {
                    qpBg.parent.removeChild(qpBg);
                }
                qpBg = null;
                qpTitleTf = null;
            }
            if(qpBg != null)
            {
                qpBigClose(qpBg.btnClose as DisplayObject,qpRoot);
                try
                {
                    qpClass("liteAssets.mobile.TouchTargets").pad(qpBg.btnClose);
                }
                catch(e2:Error)
                {
                    qpNote("close pad",e2);
                }
            }
        }
        if(qpBg != null)
        {
            return;
        }
        back = new Sprite();
        g = back.graphics;
        g.lineStyle(3,QP_TRIM,1,true);
        g.beginFill(0x333333,1);
        g.drawRoundRect(0,0,qpW,qpH,24,24);
        g.endFill();
        g.lineStyle(1,0x6A4A22,1,true);
        g.drawRoundRect(6,6,qpW - 12,qpH - 12,18,18);
        qpRoot.addChild(back);
        qpTitleTf = qpTf("",20,0xFFFFFF,true);
        qpTitleTf.y = 10;
        qpRoot.addChild(qpTitleTf);
        xb = new Sprite();
        g = xb.graphics;
        g.lineStyle(2,0xD9A93A,1,true);
        g.beginFill(0xB3140E,1);
        g.drawCircle(0,0,21);
        g.endFill();
        xt = qpTf("X",24,0xFFFFFF,true);
        xt.x = -xt.width / 2;
        xt.y = -xt.height / 2;
        xb.addChild(xt);
        xb.x = qpW - 26;
        xb.y = 24;
        xb.buttonMode = true;
        xb.mouseChildren = false;
        xb.addEventListener(MouseEvent.CLICK,qpCloseClick,false,0,true);
        qpRoot.addChild(xb);
    }
    private static function qpPlaqueDraw(w:Number) : void
    {
        var g:Graphics;
        var m:Matrix = new Matrix();
        var h:Number = QP_PLAQUE_H;
        var p:Number = 22;
        if(qpPlaque == null)
        {
            qpPlaque = new Sprite();
            qpPlaque.mouseEnabled = false;
            qpPlaque.mouseChildren = false;
            qpPlaque.filters = [new DropShadowFilter(3,90,0,0.7,6,6,1,2)];
            qpPlaque.cacheAsBitmap = true;
        }
        w = Math.round(Math.min(w,qpW - 260));
        g = qpPlaque.graphics;
        g.clear();
        m.createGradientBox(w,h,Math.PI / 2,0,0);
        g.lineStyle(5,0x2A1A08,1,true,"normal",null,"miter");
        g.beginGradientFill("linear",[0xC42A20,0x8A1410,0x5A0806],[1,1,1],[0,120,255],m);
        qpPlaquePath(g,0,0,w,h,p);
        g.endFill();
        g.lineStyle(2.5,0xE6C25A,1,true,"normal",null,"miter");
        qpPlaquePath(g,0,0,w,h,p);
        g.lineStyle(1,0xE6C25A,0.6,true,"normal",null,"miter");
        qpPlaquePath(g,5,4,w - 10,h - 8,p - 4);
        g.lineStyle();
        g.beginFill(0xFFFFFF,0.12);
        g.drawRect(p,5,w - 2 * p,(h - 10) / 2);
        g.endFill();
        qpPlaque.x = Math.round((qpW - w) / 2);
        qpPlaque.y = QP_PLAQUE_Y;
        if(qpPlaque.parent != qpRoot)
        {
            qpRoot.addChild(qpPlaque);
        }
    }
    private static function qpPlaquePath(g:Graphics, x:Number, y:Number, w:Number, h:Number, p:Number) : void
    {
        g.moveTo(x,y + h / 2);
        g.lineTo(x + p,y);
        g.lineTo(x + w - p,y);
        g.lineTo(x + w,y + h / 2);
        g.lineTo(x + w - p,y + h);
        g.lineTo(x + p,y + h);
        g.lineTo(x,y + h / 2);
    }
    private static function qpGripDraw(g:Graphics, x:Number, cy:Number) : void
    {
        var i:int;
        g.lineStyle(2.5,QP_GOLD,1,true,"normal","round");
        for(i = -1; i <= 1; i++)
        {
            g.moveTo(x,cy + i * 5);
            g.lineTo(x + 14,cy + i * 5);
        }
        g.lineStyle();
    }
    private static function qpHintStrip(text:String, x:Number, w:Number, h:Number) : Sprite
    {
        var s:Sprite = new Sprite();
        var tf:TextField = qpTf(text,13,0xFFFFFF,false,w - 12);
        s.graphics.lineStyle(1,QP_TRIM,1,true);
        s.graphics.beginFill(0x111111,0.92);
        s.graphics.drawRoundRect(0,0,w,h,10,10);
        s.graphics.endFill();
        tf.x = 6;
        tf.y = Math.max(0,Math.round((h - tf.height) / 2));
        s.addChild(tf);
        s.x = x;
        s.mouseEnabled = false;
        s.mouseChildren = false;
        return s;
    }
    private static function qpMakeView(x:Number, y:Number, w:Number, h:Number, inset:Boolean) : Sprite
    {
        var v:Sprite = new Sprite();
        var back:Shape = new Shape();
        var box:Sprite = new Sprite();
        var m:Shape = new Shape();
        var bar:Shape = new Shape();
        v.x = x;
        v.y = y;
        if(inset)
        {
            back.graphics.lineStyle(1,0x6B5428,0.9,true);
        }
        back.graphics.beginFill(0,inset ? 0.35 : 0.01);
        back.graphics.drawRoundRect(0,0,w,h,12,12);
        back.graphics.endFill();
        m.graphics.beginFill(0xFFFFFF,1);
        m.graphics.drawRect(1,1,w - 2,h - 2);
        m.graphics.endFill();
        box.mask = m;
        v.addChild(back);
        v.addChild(box);
        v.addChild(m);
        v.addChild(bar);
        v.addEventListener(MouseEvent.MOUSE_DOWN,qpDown,false,0,true);
        v.addEventListener(MouseEvent.MOUSE_WHEEL,qpWheel,false,0,true);
        qpBoxH[box] = {
            "vw":w,
            "vh":h,
            "ch":0,
            "bar":bar
        };
        return v;
    }
    private static function qpBody() : void
    {
        var sep:Shape = new Shape();
        qpTabBar = new Sprite();
        qpTabBar.x = 16;
        qpTabBar.y = QP_TOP;
        qpRoot.addChild(qpTabBar);
        qpListView = qpMakeView(16,QP_TOP + 40,qpListW,qpListH - 100,true);
        qpListBox = qpListView.getChildAt(1) as Sprite;
        qpListBar = qpListView.getChildAt(3) as Shape;
        qpRoot.addChild(qpListView);
        qpActBar = new Sprite();
        qpActBar.x = 28;
        qpActBar.y = QP_TOP + qpListH - 52;
        qpRoot.addChild(qpActBar);
        sep.graphics.lineStyle(2,QP_TRIM,0.55);
        sep.graphics.moveTo(16 + qpListW + 9,QP_TOP + 6);
        sep.graphics.lineTo(16 + qpListW + 9,QP_TOP + qpListH - 6);
        qpRoot.addChild(sep);
        qpDetView = qpMakeView(qpDetX,QP_TOP,qpDetW,qpDetH,false);
        qpDetBox = qpDetView.getChildAt(1) as Sprite;
        qpDetBar = qpDetView.getChildAt(3) as Shape;
        qpRoot.addChild(qpDetView);
        qpDetView.cacheAsBitmap = true;
        qpBtnRow = new Sprite();
        qpBtnRow.x = qpDetX;
        qpBtnRow.y = QP_TOP + qpDetH + 8;
        qpRoot.addChild(qpBtnRow);
    }
    private static function qpScrollTo(box:Sprite, y:Number) : void
    {
        var o:Object = qpBoxH[box];
        var min:Number;
        if(o == null)
        {
            return;
        }
        min = Math.min(0,o.vh - o.ch);
        box.y = Math.round(Math.max(min,Math.min(0,y)));
        qpBar(box);
    }
    private static function qpBar(box:Sprite) : void
    {
        var o:Object = qpBoxH[box];
        var g:Graphics;
        var th:Number;
        var ty:Number;
        if(o == null)
        {
            return;
        }
        g = Shape(o.bar).graphics;
        g.clear();
        if(o.ch <= o.vh + 1)
        {
            return;
        }
        th = Math.max(24,o.vh * o.vh / o.ch);
        ty = (o.vh - th) * (-box.y / (o.ch - o.vh));
        g.beginFill(QP_TRIM,0.85);
        g.drawRoundRect(o.vw - 6,ty + 3,4,th - 6,4,4);
        g.endFill();
    }
    private static function qpDown(e:MouseEvent) : void
    {
        var v:Sprite;
        var t:*;
        try
        {
            v = e.currentTarget as Sprite;
            qpEat = false;
            qpDrag = {
                "box":v.getChildAt(1) as Sprite,
                "view":v,
                "sy":v.mouseY,
                "oy":(v.getChildAt(1) as Sprite).y,
                "moved":false
            };
            qpPress = null;
            if(v == qpListView && qpJob == null)
            {
                t = e.target;
                while(t != null && t != v && !qpMovable(t))
                {
                    t = t.parent;
                }
                if(t != null && t != v && qpMovable(t))
                {
                    if(qpGripX[t] != null && t.mouseX >= Number(qpGripX[t]))
                    {
                        qpReorderStart(t as Sprite);
                    }
                    else
                    {
                        qpPress = {
                            "row":t,
                            "t":getTimer()
                        };
                    }
                }
            }
            if(qpDragStage == null && v.stage != null)
            {
                qpDragStage = v.stage;
                qpDragStage.addEventListener(MouseEvent.MOUSE_MOVE,qpMove,false,0,true);
                qpDragStage.addEventListener(MouseEvent.MOUSE_UP,qpUp,false,0,true);
            }
        }
        catch(err:Error)
        {
            qpNote("down",err);
        }
    }
    private static function qpMove(e:MouseEvent) : void
    {
        var dy:Number;
        try
        {
            if(qpDrag == null)
            {
                return;
            }
            if(qpReorder != null)
            {
                qpReorderMove();
                return;
            }
            dy = qpDrag.view.mouseY - qpDrag.sy;
            if(!qpDrag.moved && Math.abs(dy) > 8)
            {
                qpDrag.moved = true;
                qpEat = true;
                qpPress = null;
            }
            if(qpDrag.moved)
            {
                qpScrollTo(qpDrag.box,qpDrag.oy + dy);
            }
        }
        catch(err:Error)
        {
            qpNote("move",err);
            qpDragEnd();
        }
    }
    private static function qpUp(e:MouseEvent) : void
    {
        if(qpReorder != null)
        {
            qpReorderDrop();
        }
        qpDragEnd();
    }
    private static function qpDragEnd() : void
    {
        if(qpDragStage != null)
        {
            qpDragStage.removeEventListener(MouseEvent.MOUSE_MOVE,qpMove);
            qpDragStage.removeEventListener(MouseEvent.MOUSE_UP,qpUp);
            qpDragStage = null;
        }
        qpDrag = null;
        qpPress = null;
        if(qpReorder != null)
        {
            qpReorderDrop();
        }
    }
    private static function qpWheel(e:MouseEvent) : void
    {
        var box:Sprite;
        try
        {
            box = (e.currentTarget as Sprite).getChildAt(1) as Sprite;
            qpScrollTo(box,box.y + e.delta * 16);
        }
        catch(err:Error)
        {
            qpNote("wheel",err);
        }
    }
    private static function qpIdList(a:*) : Array
    {
        var out:Array = [];
        var s:*;
        if(a == null)
        {
            return out;
        }
        for each(s in a)
        {
            if(s != null && String(s) != "" && out.indexOf(String(s)) < 0)
            {
                out.push(String(s));
            }
        }
        return out;
    }
    private static function qpSignature(game:*) : String
    {
        var w:* = game.world;
        var ids:Array;
        var s:*;
        var o:*;
        var it:*;
        var inv:*;
        var sig:String;
        ids = qpViewIds(game);
        qpMode = qpTab == "p" ? "l" : (qpLevel == "" ? "g" : "q");
        sig = qpMode + ":" + qpLevel + ":" + qpGivers.length + ":" + qpPinList().length + ":" + (qpJob != null) + ":" + (qpJobMsg != "");
        for each(s in ids)
        {
            o = w.questTree[s];
            sig += "|" + s + ":";
            if(o == null)
            {
                sig += "x";
                continue;
            }
            sig += String(o.status);
            for each(it in o.turnin)
            {
                inv = w.invTree[it.ItemID];
                sig += "," + (inv != null ? int(inv.iQty) : 0);
            }
            for each(it in o.reqd)
            {
                inv = w.invTree[it.ItemID];
                sig += ";" + (inv != null ? int(inv.iQty) : 0);
            }
        }
        qpIds = ids;
        return sig;
    }
    private static function qpPoll(game:*, force:Boolean) : void
    {
        var sig:String;
        try
        {
            if(qpFrameMc == null || qpRoot == null)
            {
                return;
            }
            qpDropPump(game);
            qpTrackerHide(game);
            if(qpReorder != null || qpDropAnim != null)
            {
                return;
            }
            if(!force && qpWait == 0 && getTimer() - qpPollT < 250)
            {
                return;
            }
            qpPollT = getTimer();
            sig = qpSignature(game);
            if(qpWait > 0 && (sig != qpSig || getTimer() > qpWait))
            {
                qpWait = 0;
                force = true;
            }
            if(!force && sig == qpSig)
            {
                return;
            }
            try
            {
                game.world.checkAllQuestStatus();
            }
            catch(e1:Error)
            {
                qpNote("status",e1);
            }
            qpSig = qpSignature(game);
            qpRebuild(game);
        }
        catch(e:Error)
        {
            qpNote("poll",e);
        }
    }
    private static function qpOnceDone(w:*, o:*) : Boolean
    {
        return int(o.bOnce) == 1 && (o.iSlot < 0 || w.getQuestValue(o.iSlot) >= o.iValue);
    }
    private static function qpOrder(a:*, b:*) : int
    {
        var ra:int = a.status == "c" ? 0 : 1;
        var rb:int = b.status == "c" ? 0 : 1;
        var na:String;
        var nb:String;
        if(ra != rb)
        {
            return ra - rb;
        }
        na = String(a.sName).toLowerCase();
        nb = String(b.sName).toLowerCase();
        return na < nb ? -1 : (na > nb ? 1 : 0);
    }
    private static function qpRebuild(game:*) : void
    {
        var w:* = game.world;
        var list:Array = [];
        var s:String;
        var o:*;
        var keep:Boolean = false;
        var titleFmt:TextFormat;
        var first:String = "";
        var ready:String = "";
        if(qpMode != "g")
        {
            for each(s in qpIds)
            {
                o = w.questTree[s];
                if(o != null && !qpOnceDone(w,o))
                {
                    list.push(o);
                }
            }
            if(qpMode == "l")
            {
                list.sort(qpOrder);
            }
            list = qpApplyOrder(game,list,qpTab == "p" ? "p" : "l");
        }
        qpShown = list;
        for each(o in list)
        {
            if(String(o.QuestID) == qpSel)
            {
                keep = true;
            }
            if(first == "")
            {
                first = String(o.QuestID);
            }
            if(ready == "" && o.status == "c")
            {
                ready = String(o.QuestID);
            }
        }
        if(!keep)
        {
            qpSel = ready != "" ? ready : first;
            qpChoice = -1;
        }
        if(qpTitleTf != null)
        {
            qpTitleTf.wordWrap = false;
            qpTitleTf.autoSize = TextFieldAutoSize.LEFT;
            qpTitleTf.text = "Current Quests";
            mhTfSize(qpTitleTf,32);
            titleFmt = new TextFormat();
            titleFmt.color = 0xFFFFFF;
            qpTitleTf.setTextFormat(titleFmt);
            qpTitleTf.filters = [new DropShadowFilter(2,45,0,0.9,3,3,2,1)];
            qpTitleTf.cacheAsBitmap = true;
            qpPlaqueDraw(Math.max(300,qpTitleTf.width + 90));
            if(qpTitleTf.parent != qpRoot || qpRoot.getChildIndex(qpTitleTf) < qpRoot.getChildIndex(qpPlaque))
            {
                qpRoot.addChild(qpTitleTf);
            }
            qpTitleTf.x = int(qpW / 2 - qpTitleTf.width / 2);
            qpTitleTf.y = int(QP_PLAQUE_Y + (QP_PLAQUE_H - qpTitleTf.height) / 2);
        }
        try
        {
            qpTabsBuild();
            qpActBarBuild(game);
        }
        catch(e0:Error)
        {
            qpNote("bars",e0);
        }
        try
        {
            qpBuildList(game,list);
        }
        catch(e1:Error)
        {
            qpNote("list",e1);
        }
        try
        {
            qpBuildDetail(game);
        }
        catch(e2:Error)
        {
            qpNote("detail",e2);
        }
        qpLockUi();
    }
    private static function qpClear(c:DisplayObjectContainer) : void
    {
        while(c != null && c.numChildren > 0)
        {
            c.removeChildAt(0);
        }
    }
    private static function qpCheck(g:Graphics, cx:Number, cy:Number, r:Number) : void
    {
        g.lineStyle(1,0xFFFFFF,1,true);
        g.beginFill(0x2E9E44,1);
        g.drawCircle(cx,cy,r);
        g.endFill();
        g.lineStyle(2,0xFFFFFF,1,true);
        g.moveTo(cx - r * 0.5,cy);
        g.lineTo(cx - r * 0.15,cy + r * 0.4);
        g.lineTo(cx + r * 0.5,cy - r * 0.35);
        g.lineStyle();
    }
    private static function qpBuildList(game:*, list:Array) : void
    {
        var y:Number = 0;
        var o:*;
        var row:Sprite;
        var keepY:Number = qpListBox.y;
        var rw:Number = qpListW - 10;
        var loading:Boolean = false;
       var key:String = qpIds.join(",");
       if(key != qpLoadKey)
       {
          qpLoadKey = key;
          qpLoadAt = 0;
          qpLoadGone = false;
       }
        var s:String;
        var tf:TextField;
        qpClear(qpListBox);
        qpRowGiver = new Dictionary(true);
        qpGripX = new Dictionary(true);
        if(qpMode == "g")
        {
            y = qpGiverRows(game,rw);
            qpBoxH[qpListBox].ch = y + 4;
            qpScrollTo(qpListBox,keepY);
            return;
        }
        if(qpTab == "l")
        {
            row = qpBackRow(rw);
            qpListBox.addChild(row);
            y = QP_BACK_H;
        }
        qpListTop = y;
        for each(o in list)
        {
            row = qpQuestRow(game,o,rw);
            row.y = y;
            qpListBox.addChild(row);
            y += QP_ROW_H;
        }
        for each(s in qpIds)
        {
            if(game.world.questTree[s] == null)
            {
                loading = true;
            }
        }
        if(!loading)
       {
          qpLoadAt = 0;
          qpLoadGone = false;
       }
       else if(qpLoadAt == 0)
       {
          qpLoadAt = getTimer();
       }
       if(list.length == 0 || loading)
        {
            tf = qpTf(loading ? (qpLoadGone ? "These quests did not load. The quest ID may not exist." : "Loading quests...") : (qpMode == "l" ? "You aren\'t on any quests!" : (qpLevel == "pin" ? "No pinned quests yet. Pin one from its details." : "No quests here right now.")),14,0xDDDDDD,false,rw - 16);
            tf.x = 10;
            tf.y = y + 12;
            qpListBox.addChild(tf);
            y += tf.height + 24;
        }
        qpBoxH[qpListBox].ch = y + 4;
        qpScrollTo(qpListBox,keepY);
    }
    private static function qpQuestRow(game:*, o:*, rw:Number) : Sprite
    {
        var row:Sprite = new Sprite();
        var g:Graphics = row.graphics;
        var id:String = String(o.QuestID);
        var sel:Boolean = id == qpSel;
        var why:String = o.status == null ? qpWhy(game,o) : "";
        var ready:Boolean = o.status == "c";
        var name:TextField;
        var sub:TextField;
        var subText:String;
        var subColor:uint;
        var m:Matrix = new Matrix();
        var h:Number = QP_ROW_H - 4;
        var right:Number = rw - 6;
        var nx:Number = qpSelMode ? 42 : 12;
        var mem:DisplayObject;
        row.buttonMode = true;
        row.useHandCursor = true;
        row.mouseChildren = false;
        if(sel)
        {
            m.createGradientBox(rw,h,Math.PI / 2,0,0);
            g.lineStyle(1.5,QP_TRIM,1,true);
            g.beginGradientFill("linear",[0x7A1410,0x420807],[1,1],[0,255],m);
        }
        else
        {
            g.lineStyle(1,0x404040,1,true);
            g.beginFill(0x222222,0.92);
        }
        g.drawRoundRect(4,2,rw - 4,h,10,10);
        g.endFill();
        if(qpSelMode)
        {
            qpCheckBox(g,12,Math.round(2 + h / 2 - 11),qpPicked[id] === true);
        }
        else
        {
            qpGripDraw(g,right - 16,2 + h / 2);
            qpGripX[row] = right - 26;
            right -= 26;
        }
        if(ready)
        {
            qpCheck(g,right - 10,2 + h / 2,9);
            right -= 26;
        }
        if(qpPinFind(id) != null)
        {
            qpPinDraw(g,right - 8,2 + h / 2,1);
            right -= 18;
        }
        if(int(o.bUpg) == 1)
        {
            mem = qpMemberBadge(26);
            mem.x = nx;
            mem.y = Math.round(2 + (h - 26) / 2);
            row.addChild(mem);
            nx += 30;
        }
        name = qpTf(String(o.sName),15,sel ? QP_GOLD : (why != "" ? 0xC88080 : 0xFFFFFF),true);
        qpFit(name,right - nx - 2);
        name.x = nx;
        name.y = 5;
        row.addChild(name);
        if(ready)
        {
            subText = "Ready to turn in";
            subColor = 0x9BE35A;
        }
        else if(o.status != null)
        {
            subText = "In progress";
            subColor = 0xB4B4B4;
        }
        else if(why != "")
        {
            subText = why;
            subColor = 0xE06666;
        }
        else
        {
            subText = "Not accepted yet";
            subColor = 0xE8B84A;
        }
        if(o.sTyp != null && String(o.sTyp) != "")
        {
            subText = String(o.sTyp) + ", " + subText;
        }
        sub = qpTf(subText,12,subColor,false);
        qpFit(sub,right - nx - 2);
        sub.x = nx;
        sub.y = 25;
        row.addChild(sub);
        row.addEventListener(MouseEvent.CLICK,qpRowClick,false,0,true);
        qpRowId[row] = id;
        return row;
    }
    private static function qpRowClick(e:MouseEvent) : void
    {
        var id:*;
        try
        {
            if(qpEat)
            {
                return;
            }
            id = qpRowId[e.currentTarget];
            if(id != null && qpSelMode)
            {
                if(qpPicked[String(id)] === true)
                {
                    delete qpPicked[String(id)];
                }
                else
                {
                    qpPicked[String(id)] = true;
                }
                qpRefreshList(Main.instance.getGame());
                return;
            }
            if(id == null || id == qpSel)
            {
                return;
            }
            qpSel = String(id);
            qpChoice = -1;
            qpRebuild(Main.instance.getGame());
        }
        catch(err:Error)
        {
            qpNote("row",err);
        }
    }
    private static function qpWhy(game:*, q:*) : String
    {
        var w:* = game.world;
        var av:* = w.myAvatar;
        var it:*;
        var inv:*;
        try
        {
            if(q.bGuild != null && q.bGuild == 1)
            {
                if(av.objData.guild == null)
                {
                    return "Requires a guild.";
                }
                if(q.iReqRep > 0 && av.objData.guild.guildRep < q.iReqRep)
                {
                    return "Requires more guild reputation.";
                }
            }
            if(q.sField != null && w.getAchievement(q.sField,q.iIndex) != 0)
            {
                if(q.sField == "im0")
                {
                    return "Monthly Quests are only available once per month.";
                }
                if(q.sField == "iw0")
                {
                    return "Weekly Quests reset every Friday morning.";
                }
                return "Daily Quests are only available once per day.";
            }
            if(q.bUpg == 1 && !av.isUpgraded())
            {
                return "Upgrade is required for this quest!";
            }
            if(q.iSlot >= 0 && w.getQuestValue(q.iSlot) < q.iValue - 1)
            {
                return "Quest has not been unlocked!";
            }
            if(q.iLvl > av.objData.intLevel)
            {
                return "Unlocks at Level " + q.iLvl + ".";
            }
            if(q.iClass > 0 && av.getCPByID(q.iClass) < q.iReqCP)
            {
                return "Requires " + q.sClass + ", Rank " + game.getRankFromPoints(q.iReqCP) + ".";
            }
            if(q.FactionID > 1 && av.getRep(q.FactionID) < q.iReqRep)
            {
                return "Requires " + q.sFaction + ", Rank " + game.getRankFromPoints(q.iReqRep) + ".";
            }
            for each(it in q.reqd)
            {
                inv = w.invTree[it.ItemID];
                if(inv == null || int(inv.iQty) < int(it.iQty))
                {
                    return "Required item(s) missing.";
                }
            }
        }
        catch(e:Error)
        {
            qpNote("why",e);
        }
        return "";
    }
    private static function qpTurnState(game:*, q:*) : void
    {
        var w:* = game.world;
        var m:int = -1;
        var it:*;
        var inv:*;
        var need:int;
        var n:int;
        qpCan = false;
        qpMax = 0;
        qpEquipped = false;
        if(q.status != "c")
        {
            return;
        }
        for each(it in q.turnin)
        {
            need = int(it.iQty);
            inv = w.invTree[it.ItemID];
            if(inv == null || int(inv.iQty) < need)
            {
                m = 0;
                break;
            }
            if(w.myAvatar.isItemEquipped(int(it.ItemID)))
            {
                qpEquipped = true;
                m = 0;
                break;
            }
            n = need > 0 ? int(Math.floor(int(inv.iQty) / need)) : 250;
            if(m == -1 || m > n)
            {
                m = n;
            }
        }
        qpCan = m != 0;
        qpMax = Math.min(m,250);
        if(qpCan)
        {
            try
            {
                qpMax = int(w.maximumQuestTurnIns(int(q.QuestID)));
            }
            catch(e:Error)
            {
                qpNote("max",e);
            }
        }
    }
    private static function qpQuestTitle(name:String, w:Number) : TextField
    {
        var cls:Class;
        var src:*;
        var f:TextFormat;
        var tf:TextField = null;
        var i:int;
        var c:int;
        var plain:Boolean = true;
        i = 0;
        while(i < name.length)
        {
            c = name.charCodeAt(i);
            if(c < 32 || c > 126)
            {
                plain = false;
                break;
            }
            i++;
        }
        if(plain && qpNameTf == null && !qpNameFail)
        {
            try
            {
                cls = qpClass("LPFPanelBg") as Class;
                src = new cls();
                qpNameTf = src.tTitle as TextField;
                src.removeChild(qpNameTf);
            }
            catch(e:Error)
            {
                qpNote("title font",e);
                qpNameTf = null;
                qpNameFail = true;
            }
        }
        if(plain && qpNameTf != null)
        {
            try
            {
                tf = qpNameTf;
                if(tf.length == 0)
                {
                    tf.text = "W";
                }
                f = tf.getTextFormat(0,1);
                f = new TextFormat(f.font,24,QP_GOLD,f.bold,f.italic,false,null,null,"left");
                tf.scaleX = tf.scaleY = 1;
                tf.x = 0;
                tf.y = 0;
                tf.defaultTextFormat = f;
                tf.multiline = true;
                tf.wordWrap = true;
                tf.width = w;
                tf.autoSize = TextFieldAutoSize.LEFT;
                tf.text = name;
                tf.setTextFormat(f);
                tf.selectable = false;
                tf.mouseEnabled = false;
                tf.filters = [new DropShadowFilter(2,45,0,0.8,3,3,1,1)];
                return tf;
            }
            catch(e2:Error)
            {
                qpNote("title",e2);
                qpNameFail = true;
                qpNameTf = null;
            }
        }
        tf = qpTf(name,21,QP_GOLD,true,w);
        tf.filters = [new DropShadowFilter(2,45,0,0.8,3,3,1,1)];
        return tf;
    }
    private static function qpHeader(text:String, y:Number, dw:Number) : Number
    {
        var tf:TextField = qpTf(text,13,0xE8B84A,true);
        var line:Shape = new Shape();
        y += 6;
        tf.x = 2;
        tf.y = y;
        qpDetBox.addChild(tf);
        line.graphics.lineStyle(1,QP_TRIM,0.6);
        line.graphics.moveTo(tf.x + tf.width + 8,y + tf.height / 2);
        line.graphics.lineTo(dw,y + tf.height / 2);
        qpDetBox.addChild(line);
        return y + tf.height + 4;
    }
    private static function qpReqRows(game:*, q:*, arr:*, y:Number, dw:Number) : Number
    {
        var w:* = game.world;
        var it:*;
        var inv:*;
        var have:int;
        var need:int;
        var name:String;
        var met:Boolean;
        var row:Sprite;
        var nt:TextField;
        var ct:TextField;
        var ot:TextField;
        var obj:*;
        var d:DisplayObject;
        var slot:Sprite;
        var origin:String;
        var avail:Number;
        var h:Number = QP_REQ_H;
        for each(it in arr)
        {
            need = int(it.iQty);
            inv = w.invTree[it.ItemID];
            have = inv != null ? int(inv.iQty) : 0;
            name = "Item " + it.ItemID;
            obj = null;
            if(q.oItems != null && q.oItems[it.ItemID] != null)
            {
                obj = q.oItems[it.ItemID];
                name = String(obj.sName);
            }
            else if(inv != null && inv.sName != null)
            {
                obj = inv;
                name = String(inv.sName);
            }
            met = have >= need;
            row = new Sprite();
            row.mouseEnabled = false;
            row.graphics.beginFill(0x2A2A2A,0.75);
            row.graphics.drawRoundRect(0,0,dw,h,8,8);
            row.graphics.endFill();
            slot = qpSlot(met ? 0x5E9E3A : QP_TRIM,h - 6);
            slot.x = 3;
            slot.y = 3;
            row.addChild(slot);
            if(obj != null)
            {
                d = qpIcon(game,obj);
                if(d != null)
                {
                    qpFitIcon(d,h - 14,3 + (h - 6) / 2,h / 2);
                    row.addChild(d);
                }
            }
            ct = qpTf(have + " / " + need,15,met ? 0x7CE05A : (have > 0 ? 0xFF9A3C : 0xFF5A4A),true);
            ct.x = dw - 10 - ct.width;
            ct.y = Math.round((h - ct.height) / 2);
            row.addChild(ct);
            if(obj != null)
            {
                qpInfoMark(row,ct.x - 14,h / 2);
            }
            if(met)
            {
                qpCheck(row.graphics,ct.x - 36,h / 2,7);
            }
            avail = ct.x - 46 - (h + 4);
            if(obj != null)
            {
                row.mouseEnabled = true;
                row.mouseChildren = false;
                row.buttonMode = true;
                row.useHandCursor = true;
                row.addEventListener(MouseEvent.CLICK,qpItemClick,false,0,true);
                qpRowItem[row] = {
                    "it":obj,
                    "choice":false,
                    "ix":0
                };
            }
            nt = qpTf(name,14,met ? 0xCFCFCF : 0xFFFFFF,false);
            nt.x = h + 4;
            nt.y = Math.round((h - nt.height) / 2);
            row.addChild(nt);
            origin = qpOrigin(game,q,int(it.ItemID),obj);
            if(origin == "")
            {
                qpFit(nt,avail);
            }
            else
            {
                ot = qpTf("(" + origin + ")",12,0xB9A57A,false);
                qpFit(nt,Math.max(avail * 0.55,avail - ot.width - 6));
                ot.x = nt.x + Math.min(nt.width,nt.textWidth + 6) + 2;
                qpFit(ot,nt.x + avail - ot.x);
                ot.y = Math.round((h - ot.height) / 2) + 1;
                row.addChild(ot);
            }
            row.y = y;
            qpDetBox.addChild(row);
            y += h + 4;
        }
        return y;
    }
    private static function qpTrack(game:*) : void
    {
        var fg:DisplayObjectContainer;
        var c:* = null;
        var d:*;
        var i:int;
        var ap:* = null;
        var w:* = null;
        var now:int;
        try
        {
            w = game != null ? game.world : null;
            if(w == null)
            {
                return;
            }
            qpShopTrack(game,w);
            fg = w.FG as DisplayObjectContainer;
            if(fg != null)
            {
                for(i = fg.numChildren - 1; i >= 0 && c == null; i--)
                {
                    d = fg.getChildAt(i);
                    if(d != null && d.stage != null && d.visible && "npc" in d && "o" in d && d.npc != null)
                    {
                        c = d;
                    }
                }
            }
            if(c == null)
            {
                ap = game.apop;
                if(ap != null && ap.stage != null && ap.visible)
                {
                    c = ap;
                }
            }
            now = getTimer();
            if(c != null)
            {
                if(c != qpGiverScanSrc || now - qpGiverScanT > 400)
                {
                    qpGiverScan(c,now);
                }
                qpGiverSrc = c;
                qpGiverT = now;
                return;
            }
            if(qpGiverSrc != null && now - qpGiverT > 4000)
            {
                qpGiverSrc = null;
            }
        }
        catch(e:Error)
        {
            qpNote("track",e);
        }
    }
    private static function qpGiverScan(src:*, now:int) : void
    {
        var name:String;
        var art:DisplayObject;
        var pic:DisplayObject;
        if(qpGiverCache == null || qpGiverCache.src != src)
        {
            qpGiverCache = {
                "src":src,
                "name":"",
                "bd":null,
                "t":now
            };
        }
        qpGiverScanSrc = src;
        qpGiverScanT = now;
        qpGiverCache.t = now;
        name = qpApopName(src,true);
        if(name != "")
        {
            qpGiverCache.name = name;
        }
        art = qpApopArt(src);
        if(art != null)
        {
            pic = qpSnap(art,30);
            if(pic is Bitmap)
            {
                qpGiverCache.bd = Bitmap(pic).bitmapData;
            }
        }
    }
    private static function qpApopName(src:*, big:Boolean) : String
    {
        var name:String = "";
        var k:String;
        var best:Object;
        if(src == null)
        {
            return "";
        }
        if("npc" in src && "o" in src)
        {
            name = qpGiverText(src.cnt,0);
            if(name == "" && src.o != null)
            {
                for each(k in ["npcName","strName","sName","strNPC","strTitle","title"])
                {
                    if(name == "" && k in src.o && src.o[k] != null && String(src.o[k]).length <= 32)
                    {
                        name = String(src.o[k]);
                    }
                }
            }
            if(name == "" && big)
            {
                best = {
                    "s":0,
                    "t":""
                };
                qpGiverBig(src,src,0,best);
                name = String(best.t);
            }
        }
        else if("txtName" in src && src.txtName != null)
        {
            name = String(src.txtName.text);
        }
        return name.replace(/^\s+|\s+$/g,"");
    }
    private static function qpApopArt(src:*) : DisplayObject
    {
        var side:*;
        if(src == null)
        {
            return null;
        }
        if("npc" in src && "o" in src)
        {
            for each(side in [src.npc.npcLeft,src.npc.npcRight])
            {
                if(side != null && side.visible && side.npc != null && side.npc.numChildren > 0)
                {
                    return side.npc.getChildAt(0);
                }
            }
            return null;
        }
        if(src is DisplayObjectContainer && src.numChildren > 0)
        {
            return src.getChildAt(0);
        }
        return null;
    }
    private static function qpShopTrack(game:*, w:*) : void
    {
        var s:* = w.shopinfo;
        var it:*;
        var ids:Object;
        var merge:Boolean = false;
        if(s == null || s == qpShopRef || s.items == null)
        {
            return;
        }
        qpShopRef = s;
        try
        {
            merge = Boolean(game.isMergeShop(s));
        }
        catch(e:Error)
        {
            qpNote("merge shop",e);
            merge = false;
        }
        ids = {};
        for each(it in s.items)
        {
            if(it != null && it.ItemID != null)
            {
                ids[String(it.ItemID)] = true;
            }
        }
        qpShops[String(s.ShopID)] = {
            "n":(s.sName != null ? String(s.sName) : "Shop " + s.ShopID),
            "m":merge,
            "ids":ids
        };
    }
    private static function qpGiverBadge(game:*, q:*) : void
    {
        var src:* = qpGiverSrc;
        var cache:Object = qpGiverCache;
        var fresh:Boolean;
        var art:DisplayObject = null;
        var name:String = "";
        var pic:DisplayObject = null;
        var size:Number = 34;
        qpGiverName = "";
        qpGiverPic = null;
        qpGiverSrc = null;
        try
        {
            if(qpIdList(q.sIDs).length == 0)
            {
                return;
            }
            fresh = cache != null && getTimer() - int(cache.t) < 6000;
            if(src != null && src.stage == null && getTimer() - qpGiverT > 4000)
            {
                src = null;
            }
            if(src == null && !fresh)
            {
                return;
            }
            if(src != null)
            {
                name = qpApopName(src,false);
            }
            if(name == "" && fresh)
            {
                name = String(cache.name);
            }
            if(name == "" && src != null)
            {
                name = qpApopName(src,true);
            }
            if(src != null)
            {
                art = qpApopArt(src);
            }
            if(art != null)
            {
                pic = qpSnap(art,size - 4);
            }
            if(pic is Bitmap)
            {
                qpGiverPic = Bitmap(pic).bitmapData;
            }
            else if(fresh && cache.bd != null)
            {
                qpGiverPic = cache.bd as BitmapData;
            }
            qpGiverName = name;
        }
        catch(e:Error)
        {
            qpNote("giver",e);
        }
    }
    private static function qpGiverText(c:*, depth:int) : String
    {
        var i:int;
        var d:*;
        var s:String;
        if(c == null || depth > 4 || !(c is DisplayObjectContainer))
        {
            return "";
        }
        for(i = 0; i < c.numChildren; i++)
        {
            d = c.getChildAt(i);
            if(d is TextField && /name|npc/i.test(String(d.name)))
            {
                s = String(TextField(d).text).replace(/^\s+|\s+$/g,"");
                if(s != "" && s.length <= 32 && s.indexOf("\r") < 0 && s.indexOf("\n") < 0)
                {
                    return s;
                }
            }
            else if(d is DisplayObjectContainer)
            {
                s = qpGiverText(d,depth + 1);
                if(s != "")
                {
                    return s;
                }
            }
        }
        return "";
    }
    private static function qpGiverBig(c:*, top:*, depth:int, best:Object) : void
    {
        var i:int;
        var d:*;
        var s:String;
        var sz:Number;
        var k:Number;
        if(c == null || depth > 7 || !(c is DisplayObjectContainer))
        {
            return;
        }
        for(i = 0; i < c.numChildren; i++)
        {
            d = c.getChildAt(i);
            if(depth == 0 && "npc" in c && d == c.npc)
            {
                continue;
            }
            if(d == null || !d.visible)
            {
                continue;
            }
            sz = NaN;
            s = "";
            if(d is TextField)
            {
                if(TextField(d).wordWrap || TextField(d).multiline)
                {
                    continue;
                }
                s = String(TextField(d).text);
                k = Math.abs(d.transform.concatenatedMatrix.d / top.transform.concatenatedMatrix.d);
                sz = s.length > 0 ? Number(TextField(d).getTextFormat(0,1).size) * k : NaN;
            }
            else if(getQualifiedClassName(d) == "flash.text::StaticText")
            {
                s = String(d.text);
                sz = d.getBounds(top).height / 1.15;
            }
            else if(d is DisplayObjectContainer && !(d is Sprite && Sprite(d).buttonMode))
            {
                qpGiverBig(d,top,depth + 1,best);
                continue;
            }
            s = s.replace(/^\s+|\s+$/g,"");
            if(s == "" || s.length > 32 || s.indexOf("\r") >= 0 || s.indexOf("\n") >= 0 || QP_NOT_NAMES.indexOf(s.toLowerCase()) >= 0)
            {
                continue;
            }
            if(!isNaN(sz) && sz > best.s)
            {
                best.s = sz;
                best.t = s;
            }
        }
    }
    private static function qpSnap(art:DisplayObject, size:Number) : DisplayObject
    {
        var r:Rectangle;
        var side:Number;
        var bd:BitmapData;
        var m:Matrix;
        var k:Number;
        var bmp:Bitmap;
        var px:int = 96;
        var top:Number;
        try
        {
            r = art.getBounds(art);
            if(r.width < 2 || r.height < 2)
            {
                return null;
            }
            if(r.height <= r.width * 1.6)
            {
                side = Math.max(r.width,r.height);
                top = r.y + r.height / 2 - side / 2;
            }
            else
            {
                side = Math.min(r.width,r.height * 0.42);
                top = r.y;
            }
            k = px / side;
            m = new Matrix();
            m.translate(-(r.x + r.width / 2 - side / 2),-top);
            m.scale(k,k);
            bd = new BitmapData(px,px,true,0);
            bd.draw(art,m,null,null,null,true);
            bmp = new Bitmap(bd,"auto",true);
            bmp.width = size;
            bmp.height = size;
            return bmp;
        }
        catch(e:Error)
        {
            qpNote("giver art",e);
        }
        return null;
    }
    private static function qpWatch(game:*) : void
    {
        var sfc:* = game.sfc;
        if(sfc == null || sfc == qpDropSfc)
        {
            return;
        }
        if(qpDropSfc != null)
        {
            qpDropSfc.removeEventListener(SFSEvent.onExtensionResponse,qpPacket);
        }
        qpDropSfc = sfc;
        sfc.addEventListener(SFSEvent.onExtensionResponse,qpPacket,false,0,true);
    }
    private static function qpPacket(evt:*) : void
    {
        var o:*;
        var game:*;
        var mon:*;
        var key:String;
        var name:String = "";
        var it:*;
        var items:Object;
        try
        {
            o = evt.params.dataObj;
            if(o == null || typeof o != "object" || o.MonMapID == null || o.items == null || typeof o.items != "object")
            {
                return;
            }
            game = Main.instance.getGame();
            key = "";
            for each(mon in game.world.monsters)
            {
                if(mon != null && mon.objData != null && int(mon.objData.MonMapID) == int(o.MonMapID))
                {
                    key = String(mon.objData.MonID);
                    name = String(mon.objData.strMonName);
                    break;
                }
            }
            if(qpDropBusy != null && int(qpDropBusy.mm) == int(o.MonMapID))
            {
                key = String(qpDropBusy.id);
                name = String(qpDropBusy.n);
                qpDropBusy = null;
            }
            if(key == "")
            {
                return;
            }
            items = {};
            for each(it in o.items)
            {
                if(it != null && it.ItemID != null && it.iRate != null)
                {
                    items[String(it.ItemID)] = qpRate(it);
                }
            }
            qpDrops[key] = {
                "n":name,
                "it":items
            };
            qpDropGot++;
            if(qpRoot != null && qpDetBox != null && qpSel != "")
            {
                qpBuildDetail(game);
            }
        }
        catch(e:Error)
        {
            qpNote("drops",e);
        }
    }
    private static function qpRate(it:*) : String
    {
        var r:Number = Number(it.iRate);
        var div:Number = it.bVaryQty == true ? Math.max(1,int(it.iQty)) : 1;
        if(isNaN(r))
        {
            return "";
        }
        r = Math.min(100,r / div);
        return (r == int(r) ? String(int(r)) : r.toFixed(2)) + "%" + (div > 1 ? " ea" : "");
    }
    private static function qpDropPump(game:*) : void
    {
        var w:* = game.world;
        var key:String;
        var mon:*;
        var seen:Object;
        var id:String;
        var job:Object;
        try
        {
            if(w == null || game.sfc == null)
            {
                return;
            }
            qpWatch(game);
            key = String(w.strMapName) + ":" + String(w.curRoom) + ":" + (w.monsters != null ? w.monsters.length : 0);
            if(key != qpDropMap)
            {
                qpDropMap = key;
                qpDropQueue = [];
                qpDropBusy = null;
                seen = {};
                for each(mon in w.monsters)
                {
                    if(mon == null || mon.objData == null || mon.objData.MonMapID == null)
                    {
                        continue;
                    }
                    id = String(mon.objData.MonID);
                    if(seen[id] || qpDrops[id] != null)
                    {
                        continue;
                    }
                    seen[id] = true;
                    qpDropQueue.push({
                        "mm":int(mon.objData.MonMapID),
                        "id":id,
                        "n":String(mon.objData.strMonName)
                    });
                    if(qpDropQueue.length >= 16)
                    {
                        break;
                    }
                }
            }
            if(qpDropBusy != null && getTimer() - int(qpDropBusy.t) > 5000)
            {
                qpDropBusy = null;
            }
            if(qpDropBusy != null || qpDropQueue.length == 0 || getTimer() < qpDropNext)
            {
                return;
            }
            job = qpDropQueue.shift();
            if(qpDrops[job.id] != null)
            {
                return;
            }
            job.t = getTimer();
            qpDropBusy = job;
            qpDropNext = getTimer() + 700;
            qpDropAsked++;
            game.sfc.sendXtMessage("zm","getMonsterDrops",[job.mm],"str",w.curRoom);
        }
        catch(e:Error)
        {
            qpNote("drop ask",e);
            qpDropBusy = null;
        }
    }
    private static function qpOrigin(game:*, q:*, id:int, obj:*) : String
    {
        var w:* = game.world;
        var key:String = String(id);
        var k:String;
        var hits:Array = [];
        var d:Object;
        var t:*;
        var list:*;
        var r:*;
        var g:String;
        var s:Object;
        try
        {
            for(k in qpDrops)
            {
                d = qpDrops[k];
                if(d.it[key] != null)
                {
                    hits.push({
                        "n":d.n,
                        "r":String(d.it[key]),
                        "v":parseFloat(String(d.it[key]))
                    });
                }
            }
            if(hits.length > 0)
            {
                hits.sortOn("v",Array.NUMERIC | Array.DESCENDING);
                return hits[0].n + ", " + hits[0].r + (hits.length > 1 ? " +" + (hits.length - 1) + " more" : "");
            }
            for(k in w.questTree)
            {
                t = w.questTree[k];
                if(t == null || t == q || t.oRewards == null)
                {
                    continue;
                }
                for each(g in ["itemsS","itemsC","itemsR","itemsrand"])
                {
                    list = t.oRewards[g];
                    for each(r in list)
                    {
                        if(r != null && int(r.ItemID) == id)
                        {
                            return "Reward: " + String(t.sName);
                        }
                    }
                }
            }
            for(k in qpShops)
            {
                s = qpShops[k];
                if(s.ids[key])
                {
                    return (s.m ? "Merge: " : "Shop: ") + s.n;
                }
            }
        }
        catch(e:Error)
        {
            qpNote("origin",e);
        }
        if(qpOrigins[key] != null)
        {
            return String(qpOrigins[key]);
        }
        if(obj != null && obj.sName != null && qpOriginNames[qpNameKey(String(obj.sName))] != null)
        {
            return String(qpOriginNames[qpNameKey(String(obj.sName))]);
        }
        return "";
    }
    private static function qpNameKey(s:String) : String
    {
        return s.replace(/^\s+|\s+$/g,"").replace(/\s+/g," ").toLowerCase();
    }
    public static function questOrigins(json:String) : String
    {
        var o:*;
        var k:String;
        var n:int = 0;
        var game:*;
        var id:String;
        var isId:Boolean;
        try
        {
            if(json == null || json == "" || json == "null")
            {
                qpOrigins = {};
                qpOriginNames = {};
            }
            else
            {
                o = JSON.parse(json);
                if(o == null || typeof o != "object")
                {
                    return "{\"ok\":false,\"error\":\"not an object\"}";
                }
                for(k in o)
                {
                    id = k.replace(/^\s+|\s+$/g,"");
                    isId = /^\d+$/.test(id);
                    id = isId ? String(int(id)) : qpNameKey(id);
                    if(id == "")
                    {
                        continue;
                    }
                    if(o[k] == null || String(o[k]) == "")
                    {
                        if(isId)
                        {
                            delete qpOrigins[id];
                        }
                        else
                        {
                            delete qpOriginNames[id];
                        }
                    }
                    else if(isId)
                    {
                        qpOrigins[id] = String(o[k]).substr(0,60);
                    }
                    else
                    {
                        qpOriginNames[id] = String(o[k]).substr(0,60);
                    }
                }
            }
            n = qpCount(qpOrigins) + qpCount(qpOriginNames);
            game = Main.instance.getGame();
            if(game != null && qpRoot != null && qpDetBox != null && qpSel != "")
            {
                qpBuildDetail(game);
            }
            return "{\"ok\":true,\"count\":" + n + "}";
        }
        catch(e:Error)
        {
            qpNote("origins",e);
            return "{\"ok\":false,\"error\":\"" + qpEsc(String(e.message)) + "\"}";
        }
        return "{\"ok\":false}";
    }
    private static function qpIcon(game:*, it:*) : DisplayObject
    {
        var art:* = qpArt();
        var link:String = "";
        var d:DisplayObject = null;
        var c:Class;
        try
        {
            if(String(it.sType).toLowerCase() == "enhancement")
            {
                link = String(game.getIconBySlot(it.sES));
            }
            else if(art != null)
            {
                link = String(art.itemLinkage(it));
            }
            else if(it.sIcon == null || it.sIcon == "" || it.sIcon == "none")
            {
                link = String(it.sLink).toLowerCase() != "none" ? "iidesign" : "iibag";
            }
            else
            {
                link = String(it.sIcon);
            }
            if(art != null)
            {
                d = art.icon(game,link) as DisplayObject;
                if(d == null)
                {
                    d = art.icon(game,"iibag") as DisplayObject;
                }
            }
            else
            {
                c = game.world.getClass(link) as Class;
                d = new c() as DisplayObject;
            }
        }
        catch(e:Error)
        {
            qpNote("icon " + link,e);
            d = null;
        }
        return d;
    }
    private static function qpFitIcon(d:DisplayObject, box:Number, cx:Number, cy:Number) : void
    {
        var r:Rectangle = d.getBounds(d);
        var k:Number;
        if(r.width <= 0 || r.height <= 0)
        {
            return;
        }
        k = Math.min(box / r.width,box / r.height);
        if(k > 2)
        {
            k = 2;
        }
        d.scaleX = d.scaleY = k;
        d.x = cx - (r.x + r.width / 2) * k;
        d.y = cy - (r.y + r.height / 2) * k;
    }
    private static function qpSlot(stroke:uint, size:Number) : Sprite
    {
        var s:Sprite = new Sprite();
        var m:Matrix = new Matrix();
        m.createGradientBox(size,size,0,0,0);
        s.graphics.beginGradientFill("radial",[0x3A2C1C,0x140E08],[1,1],[0,255],m);
        s.graphics.lineStyle(2,stroke,1,true);
        s.graphics.drawRoundRect(1,1,size - 2,size - 2,size * 0.28,size * 0.28);
        s.graphics.endFill();
        s.mouseEnabled = false;
        s.mouseChildren = false;
        return s;
    }
    private static function qpOwned(game:*, it:*) : Boolean
    {
        var list:*;
        var o:*;
        try
        {
            list = int(it.bHouse) == 1 ? game.world.myAvatar.houseitems : game.world.myAvatar.items;
            for each(o in list)
            {
                if(o.ItemID == it.ItemID)
                {
                    return true;
                }
            }
            if(game.world.bankinfo != null && game.world.bankinfo.isItemInBank(it.ItemID))
            {
                return true;
            }
        }
        catch(e:Error)
        {
            qpNote("owned",e);
        }
        return false;
    }
    private static function qpCurrency(game:*, q:*, y:Number, dw:Number) : Number
    {
        var atts:Array = [];
        var cls:Class = null;
        var i:int;
        var x:Number = 0;
        var card:Sprite;
        try
        {
            if(int(q.iGold) > 0)
            {
                atts.push({
                    "t":"gold",
                    "q":int(q.iGold)
                });
            }
            if(int(q.iExp) > 0)
            {
                atts.push({
                    "t":"xp",
                    "q":int(q.iExp),
                    "ic":"iXP"
                });
            }
            if(q.metaValues != null && q.metaValues.freeac != null && int(q.metaValues.freeac) > 0)
            {
                atts.push({
                    "t":"ac",
                    "q":int(q.metaValues.freeac)
                });
            }
            if(int(q.FactionID) > 1 && int(q.iRep) > 0)
            {
                atts.push({
                    "t":"rep",
                    "q":int(q.iRep),
                    "n":String(q.sFaction),
                    "tip":int(q.iRep) + " reputation for " + q.sFaction
                });
            }
        }
        catch(e0:Error)
        {
            qpNote("currency",e0);
        }
        if(atts.length == 0)
        {
            return y;
        }
        try
        {
            cls = qpClass("liteAssets.draw.MailCard") as Class;
        }
        catch(e1:Error)
        {
            qpNote("MailCard",e1);
            cls = null;
        }
        y += 4;
        i = 0;
        while(i < atts.length)
        {
            card = null;
            if(cls != null)
            {
                try
                {
                    card = new cls(game,atts[i],i) as Sprite;
                    qpCards.push(card);
                }
                catch(e2:Error)
                {
                    qpNote("card",e2);
                    card = null;
                }
            }
            if(card == null)
            {
                card = qpOwnCard(game,atts[i]);
            }
            if(x + 64 > dw)
            {
                x = 0;
                y += 82;
            }
            card.x = x;
            card.y = y;
            qpDetBox.addChild(card);
            x += 74;
            i++;
        }
        return y + 82;
    }
    private static function qpOwnCard(game:*, att:Object) : Sprite
    {
        var card:Sprite = new Sprite();
        var links:Object = {
            "gold":"LPFIconGold",
            "xp":"iXP",
            "ac":"LPFIconCoins",
            "rep":"repBoost"
        };
        var strokes:Object = {
            "gold":0xE0B400,
            "xp":0x7CFC00,
            "ac":0xFFB400,
            "rep":0xB57EDC
        };
        var names:Object = {
            "gold":"Gold",
            "xp":"XP",
            "ac":"AC"
        };
        var slot:Sprite = qpSlot(uint(strokes[att.t]),56);
        var d:DisplayObject = null;
        var art:* = qpArt();
        var qt:TextField;
        var lt:TextField;
        slot.x = 4;
        card.addChild(slot);
        try
        {
            d = art != null ? art.icon(game,links[att.t]) as DisplayObject : null;
        }
        catch(e:Error)
        {
            qpNote("own card icon",e);
            d = null;
        }
        if(d != null)
        {
            qpFitIcon(d,36,32,28);
            card.addChild(d);
        }
        qt = qpTf(String(att.q),12,0xFFFFFF,true);
        qt.filters = [new GlowFilter(0,1,3,3,4)];
        qt.x = Math.round(57 - qt.width);
        qt.y = Math.round(54 - qt.height);
        card.addChild(qt);
        lt = qpTf(names[att.t] != null ? String(names[att.t]) : String(att.n),10,0xE8DCC0,false);
        qpFit(lt,64);
        lt.x = Math.round(32 - lt.width / 2);
        lt.y = 58;
        card.addChild(lt);
        return card;
    }
    private static function qpItemRewards(game:*, q:*, y:Number, dw:Number) : Number
    {
        var keys:Array = ["itemsS","itemsC","itemsR","itemsrand"];
        var heads:Array = ["","CHOOSE ONE REWARD","CHANCE REWARDS","RANDOM REWARD"];
        var k:int;
        var group:*;
        var it:*;
        var key:String;
        var n:int;
        var c:*;
        var rate:String;
        var r:*;
        var row:Sprite;
        var tf:TextField;
        if(q.oRewards == null)
        {
            return y;
        }
        k = 0;
        while(k < keys.length)
        {
            key = keys[k];
            group = q.oRewards[key];
            n = 0;
            if(group != null)
            {
                for(c in group)
                {
                    n++;
                }
            }
            if(n > 0)
            {
                if(heads[k] != "")
                {
                    tf = qpTf(heads[k],12,0xD8C8A0,true);
                    tf.x = 2;
                    tf.y = y + 2;
                    qpDetBox.addChild(tf);
                    y += tf.height + 4;
                }
                if(key == "itemsC" && qpCan && qpChoice == -1)
                {
                    tf = qpTf("Tap the reward you want, then Turn In.",13,0xFFCC33,false);
                    tf.x = 2;
                    tf.y = y;
                    qpDetBox.addChild(tf);
                    y += tf.height + 4;
                }
                for each(it in group)
                {
                    rate = "";
                    if(key == "itemsR")
                    {
                        for each(r in q.reward)
                        {
                            if(r.ItemID == it.ItemID && int(r.iQty) == int(it.iQty))
                            {
                                rate = String(r.iRate);
                            }
                        }
                    }
                    else if(key == "itemsrand")
                    {
                        rate = Number(100 / n).toFixed(2);
                    }
                    row = qpItemRow(game,it,rate,key == "itemsC",dw);
                    row.y = y;
                    qpDetBox.addChild(row);
                    y += 58;
                }
            }
            k++;
        }
        return y;
    }
    private static function qpItemRow(game:*, it:*, rate:String, choice:Boolean, dw:Number) : Sprite
    {
        var row:Sprite = new Sprite();
        var g:Graphics = row.graphics;
        var chosen:Boolean = choice && int(it.ItemID) == qpChoice;
        var upg:Boolean = int(it.bUpg) == 1;
        var slot:Sprite = qpSlot(upg ? 0xFCC749 : QP_TRIM,46);
        var d:DisplayObject = qpIcon(game,it);
        var marks:Shape = new Shape();
        var nt:TextField;
        var tt:TextField;
        var qt:TextField = null;
        var ac:TextField;
        var m:Matrix = new Matrix();
        var right:Number = dw - 10;
        var typeText:String;
        var infoX:Number;
        if(chosen)
        {
            m.createGradientBox(dw,52,Math.PI / 2,0,0);
            g.lineStyle(2,QP_GOLD,1,true);
            g.beginGradientFill("linear",[0x7A1410,0x420807],[1,1],[0,255],m);
        }
        else
        {
            g.lineStyle(1,choice && qpCan ? 0x8A6A2A : 0x4A4030,1,true);
            g.beginFill(0x262626,0.9);
        }
        g.drawRoundRect(0,0,dw,52,10,10);
        g.endFill();
        slot.x = 4;
        slot.y = 3;
        row.addChild(slot);
        if(d != null)
        {
            qpFitIcon(d,34,27,26);
            row.addChild(d);
        }
        if(int(it.bCoins) == 1)
        {
            ac = qpTf("AC",9,0xE0B400,true);
            ac.x = 7;
            ac.y = 4;
            row.addChild(ac);
        }
        if(qpOwned(game,it))
        {
            qpCheck(marks.graphics,45,9,7);
        }
        row.addChild(marks);
        if(int(it.iQty) > 1)
        {
            qt = qpTf("x" + int(it.iQty),16,0xFFFFFF,true);
            qt.x = right - qt.width;
            qt.y = Math.round((52 - qt.height) / 2);
            row.addChild(qt);
            right = qt.x - 8;
        }
        infoX = right - 10;
        qpInfoMark(row,infoX,26);
        right -= 26;
        if(chosen)
        {
            qpCheck(marks.graphics,right - 10,26,10);
            right -= 26;
        }
        nt = qpTf(String(it.sName),14,chosen ? QP_GOLD : (upg ? 0xFCC749 : 0xFFFFFF),true);
        qpFit(nt,right - 58);
        nt.x = 58;
        nt.y = 7;
        row.addChild(nt);
        typeText = String(it.sType);
        if(rate != "")
        {
            typeText += " (" + rate + "%)";
        }
        if(chosen)
        {
            typeText += ", chosen";
        }
        tt = qpTf(typeText,12,0xA8A8A8,false);
        qpFit(tt,right - 58);
        tt.x = 58;
        tt.y = 28;
        row.addChild(tt);
        if(chosen)
        {
            row.filters = [new GlowFilter(QP_GOLD,1,6,6,2,1,true)];
        }
        row.buttonMode = true;
        row.useHandCursor = true;
        row.mouseChildren = false;
        row.addEventListener(MouseEvent.CLICK,qpItemClick,false,0,true);
        qpRowItem[row] = {
            "it":it,
            "choice":choice,
            "ix":infoX
        };
        return row;
    }
    private static function qpItemClick(e:MouseEvent) : void
    {
        var info:Object;
        var game:* = Main.instance.getGame();
        try
        {
            if(qpEat)
            {
                return;
            }
            info = qpRowItem[e.currentTarget];
            if(info == null)
            {
                return;
            }
            if(info.choice && qpCan && qpWait == 0 && (e.currentTarget as Sprite).mouseX < Number(info.ix) - 18)
            {
                qpChoice = int(info.it.ItemID);
                qpBuildDetail(game);
                return;
            }
            qpInfoOpen(game,info.it);
        }
        catch(err:Error)
        {
            qpNote("item",err);
        }
    }
    private static function qpBigClose(b:DisplayObject, space:DisplayObject) : void
    {
        var r0:Rectangle;
        var r1:Rectangle;
        if(b == null)
        {
            return;
        }
        try
        {
            r0 = b.getBounds(space);
            b.scaleX *= 1.6;
            b.scaleY *= 1.6;
            r1 = b.getBounds(space);
            b.x += r0.right - r1.right;
            b.y += r0.top + r0.height / 2 - (r1.top + r1.height / 2);
        }
        catch(e:Error)
        {
            qpNote("big close",e);
        }
    }
    private static function qpCloseHit(b:DisplayObject, owner:Sprite, fn:Function) : void
    {
        var r:Rectangle;
        var p:DisplayObjectContainer;
        var dy:Number = 0;
        var dx:Number = 0;
        var hit:Sprite;
        var rad:Number;
        if(b == null || b.stage == null)
        {
            return;
        }
        try
        {
            p = b.parent;
            r = b.getBounds(b.stage);
            if(r.top < 2)
            {
                dy = p.globalToLocal(new Point(0,2)).y - p.globalToLocal(new Point(0,r.top)).y;
            }
            if(r.right > MH_STAGE_W - 2)
            {
                dx = p.globalToLocal(new Point(MH_STAGE_W - 2,0)).x - p.globalToLocal(new Point(r.right,0)).x;
            }
            b.x += dx;
            b.y += dy;
            r = b.getBounds(owner);
            rad = Math.max(26,Math.max(r.width,r.height) / 2 + 6);
            hit = new Sprite();
            hit.graphics.beginFill(0,0);
            hit.graphics.drawCircle(0,0,rad);
            hit.graphics.endFill();
            hit.x = r.x + r.width / 2;
            hit.y = r.y + r.height / 2;
            hit.buttonMode = true;
            hit.useHandCursor = true;
            hit.addEventListener(MouseEvent.CLICK,fn,false,0,true);
            owner.addChild(hit);
        }
        catch(e:Error)
        {
            qpNote("close hit",e);
        }
    }
    private static function qpInfoMark(row:Sprite, cx:Number, cy:Number) : void
    {
        var s:Shape = new Shape();
        var tf:TextField = qpTf("i",13,0xE8B84A,true);
        s.graphics.lineStyle(1.5,QP_TRIM,0.9,true);
        s.graphics.beginFill(0x1A140C,0.9);
        s.graphics.drawCircle(cx,cy,9);
        s.graphics.endFill();
        tf.x = Math.round(cx - tf.width / 2);
        tf.y = Math.round(cy - tf.height / 2);
        row.addChild(s);
        row.addChild(tf);
    }
    private static function qpInfoHtml(game:*, o:Object) : String
    {
        var html:String;
        try
        {
            html = String(game.getItemInfoStringB(o));
            html = html.replace(/^<font size='12'><b>[\s\S]*?<\/b><\/font><br>/,"");
            html = html.replace(/size='(\d+)'/g,function(... a):String
            {
                return "size='" + (int(a[1]) + 4) + "'";
            });
            return html;
        }
        catch(e:Error)
        {
            qpNote("item text",e);
        }
        return "";
    }
    private static function qpBoosts(o:Object) : Array
    {
        var out:Array = [];
        var parsed:Object = null;
        var k:String;
        var art:Object = {
            "dmgBoost":"damageBoost",
            "classBoost":"classBoost",
            "goldBoost":"goldBoost",
            "repBoost":"repBoost",
            "xpBoost":"xpBoost"
        };
        if(o.sMeta == null || String(o.sMeta).indexOf(":") < 0)
        {
            return out;
        }
        try
        {
            parsed = qpClass("liteAssets.draw.BoostIcons").parse(o.sMeta);
        }
        catch(e:Error)
        {
            qpNote("boosts",e);
            parsed = null;
        }
        if(parsed == null)
        {
            return out;
        }
        for each(k in ["dmgBoost","classBoost","goldBoost","repBoost","xpBoost"])
        {
            if(parsed[k] != null)
            {
                out.push({
                    "a":art[k],
                    "t":String(parsed[k])
                });
            }
        }
        return out;
    }
    private static function qpInfoOpen(game:*, it:*) : void
    {
        var o:Object = {};
        var k:String;
        var w:* = game.world;
        var W:Number;
        var bw:Number;
        var cw:Number;
        var c:Sprite = new Sprite();
        var y:Number = 0;
        var slot:Sprite;
        var d:DisplayObject;
        var tf:TextField;
        var tags:Array = [];
        var html:String;
        var art:* = qpArt();
        var lines:Array = [];
        var pat:*;
        var base:Number;
        var hit:Number;
        var rng:Number;
        var boosts:Array;
        var b:Object;
        var bi:DisplayObject;
        var btn:Sprite;
        var H:Number;
        var view:Sprite;
        var box:Sprite;
        var catcher:Sprite;
        var pop:Sprite;
        var cls:Class = null;
        var bg:* = null;
        var g:Graphics;
        var xb:Sprite;
        var xt:TextField;
        var es:String;
        qpInfoClose();
        if(qpRoot == null || it == null)
        {
            return;
        }
        try
        {
            for(k in it)
            {
                o[k] = it[k];
            }
            es = String(o.sES);
            W = Math.round(Math.min(560,qpW - 120));
            bw = W - 32;
            cw = bw - 16;
            slot = qpSlot(int(o.bUpg) == 1 ? 0xFCC749 : QP_TRIM,60);
            c.addChild(slot);
            d = qpIcon(game,o);
            if(d != null)
            {
                qpFitIcon(d,46,30,30);
                c.addChild(d);
            }
            tf = qpTf(String(o.sName),18,int(o.bUpg) == 1 ? 0xFCC749 : QP_GOLD,true);
            qpFit(tf,cw - 70);
            tf.x = 70;
            tf.y = 4;
            c.addChild(tf);
            if(int(o.bCoins) == 1)
            {
                tags.push("AC item");
            }
            if(int(o.bUpg) == 1)
            {
                tags.push("Member only");
            }
            if(int(o.bTemp) == 1)
            {
                tags.push("Temporary item");
            }
            if(int(o.bHouse) == 1)
            {
                tags.push("House item");
            }
            if(int(o.iStk) > 1)
            {
                tags.push("Stacks to " + int(o.iStk));
            }
            if(tags.length > 0)
            {
                tf = qpTf(tags.join("  |  "),13,0xB9A57A,false);
                qpFit(tf,cw - 70);
                tf.x = 70;
                tf.y = 32;
                c.addChild(tf);
            }
            y = 68;
            html = o.sDesc != null && o.sType != null ? qpInfoHtml(game,o) : "";
            if(html != "")
            {
                tf = qpTf("",14,0xFFFFFF,false,cw);
                tf.htmlText = art != null ? String(art.embedHtml(html)) : html;
                if(art != null)
                {
                    try
                    {
                        art.cover(tf);
                    }
                    catch(e1:Error)
                    {
                        qpNote("item cover",e1);
                    }
                }
            }
            else
            {
                if(o.sType != null)
                {
                    lines.push(String(o.sType));
                }
                if(o.iRty != null)
                {
                    try
                    {
                        lines.push(String(game.getRarityString(int(o.iRty) == 0 ? 25 : int(o.iRty))) + " Rarity");
                    }
                    catch(e2:Error)
                    {
                        qpNote("rarity",e2);
                    }
                }
                if(int(o.iLvl) > 0)
                {
                    lines.push("Level " + int(o.iLvl));
                }
                if(o.sDesc != null && String(o.sDesc) != "")
                {
                    lines.push("");
                    lines.push(String(o.sDesc));
                }
                tf = qpTf(lines.join("\n"),14,0xE6DCC8,false,cw);
            }
            tf.x = 2;
            tf.y = y;
            c.addChild(tf);
            y += tf.height + 8;
            lines = [];
            if(["Weapon","he","ar","ba"].indexOf(es) >= 0 && int(o.EnhID) > 0)
            {
                try
                {
                    w.initPatternTree();
                    pat = w.enhPatternTree[o.EnhPatternID != null ? o.EnhPatternID : o.PatternID];
                    if(pat != null)
                    {
                        lines.push("Enhancement: " + String(game.getDisplayEnhName(pat)) + (int(o.EnhLvl) > 0 ? ", Level " + int(o.EnhLvl) : ""));
                    }
                    if(es == "Weapon")
                    {
                        base = Number(game.getBaseHPByLevel(int(o.EnhLvl)));
                        hit = Math.round(Math.round(base / 20) * 2);
                        rng = Number(o.iRng) / 100;
                        if(!isNaN(hit) && !isNaN(rng))
                        {
                            lines.push("Damage: " + Math.floor(hit - hit * rng) + " - " + Math.ceil(hit + hit * rng) + (o.sElmt != null ? " " + String(o.sElmt) : ""));
                        }
                    }
                }
                catch(e3:Error)
                {
                    qpNote("item enh",e3);
                }
            }
            if(lines.length > 0)
            {
                tf = qpTf(lines.join("\n"),14,0x7FD4FF,true,cw);
                tf.x = 2;
                tf.y = y;
                c.addChild(tf);
                y += tf.height + 8;
            }
            boosts = qpBoosts(o);
            if(boosts.length > 0)
            {
                tf = qpTf("BOOSTS",13,0xE8B84A,true);
                tf.x = 2;
                tf.y = y;
                c.addChild(tf);
                y += tf.height + 4;
                for each(b in boosts)
                {
                    bi = null;
                    try
                    {
                        bi = new (qpClass(String(b.a)) as Class)() as DisplayObject;
                    }
                    catch(e4:Error)
                    {
                        qpNote("boost art " + b.a,e4);
                        bi = null;
                    }
                    tf = qpTf(String(b.t),15,0x9BE35A,true,cw - 40);
                    if(bi != null)
                    {
                        qpFitIcon(bi,26,15,y + Math.max(15,tf.height / 2));
                        c.addChild(bi);
                    }
                    tf.x = 36;
                    tf.y = y + Math.max(0,15 - tf.height / 2);
                    c.addChild(tf);
                    y += Math.max(32,tf.height + 6);
                }
                y += 4;
            }
            if(["Weapon","he","ba","ar","co","pe","mi","ho","hi"].indexOf(es) >= 0)
            {
                qpInfoItem = it;
                btn = qpButton("Preview","green",130,38,qpInfoPreview);
                btn.x = 2;
                btn.y = y + 4;
                c.addChild(btn);
                y += 50;
            }
            H = Math.round(Math.min(qpH - 40,46 + y + 22));
            pop = new Sprite();
            catcher = new Sprite();
            catcher.graphics.beginFill(0,0.5);
            catcher.graphics.drawRect(-40,-30,qpW + 80,qpH + 60);
            catcher.graphics.endFill();
            catcher.addEventListener(MouseEvent.CLICK,qpInfoCloseClick,false,0,true);
            qpInfo = new Sprite();
            qpInfo.name = "mvsQuestItemInfo";
            qpInfo.addChild(catcher);
            pop.x = Math.round((qpW - W) / 2);
            pop.y = Math.round((qpH - H) / 2) + 8;
            try
            {
                cls = qpClass("LPFPanelBg") as Class;
                bg = new cls();
                bg.frame.width = W;
                bg.frame.height = H;
                bg.bg.width = W - 12;
                bg.bg.height = H - 10;
                bg.btnClose.x = W - 31;
                bg.dragonRight.x = bg.frame.width + 21;
                bg.tTitle.text = "Item Details";
                bg.tTitle.x = int(W / 2 - bg.tTitle.width / 2);
                pop.addChild(bg);
                qpBigClose(bg.btnClose as DisplayObject,pop);
                bg.btnClose.addEventListener(MouseEvent.CLICK,qpInfoCloseClick,false,0,true);
            }
            catch(e5:Error)
            {
                qpNote("item frame",e5);
                if(bg != null && bg.parent != null)
                {
                    bg.parent.removeChild(bg);
                }
                bg = null;
            }
            if(bg == null)
            {
                g = pop.graphics;
                g.lineStyle(3,QP_TRIM,1,true);
                g.beginFill(0x333333,1);
                g.drawRoundRect(0,0,W,H,24,24);
                g.endFill();
                tf = qpTf("Item Details",18,0xFFFFFF,true);
                tf.x = Math.round((W - tf.width) / 2);
                tf.y = 10;
                pop.addChild(tf);
                xb = new Sprite();
                g = xb.graphics;
                g.lineStyle(2,0xD9A93A,1,true);
                g.beginFill(0xB3140E,1);
                g.drawCircle(0,0,21);
                g.endFill();
                xt = qpTf("X",24,0xFFFFFF,true);
                xt.x = -xt.width / 2;
                xt.y = -xt.height / 2;
                xb.addChild(xt);
                xb.x = W - 26;
                xb.y = 24;
                xb.buttonMode = true;
                xb.mouseChildren = false;
                xb.addEventListener(MouseEvent.CLICK,qpInfoCloseClick,false,0,true);
                pop.addChild(xb);
            }
            view = qpMakeView(16,46,bw,H - 46 - 14,true);
            box = view.getChildAt(1) as Sprite;
            c.x = 6;
            c.y = 6;
            box.addChild(c);
            qpBoxH[box].ch = y + 12;
            pop.addChild(view);
            qpInfo.addChild(pop);
            qpRoot.addChild(qpInfo);
            qpScrollTo(box,0);
            if(bg != null)
            {
                qpCloseHit(bg.btnClose as DisplayObject,pop,qpInfoCloseClick);
            }
        }
        catch(e:Error)
        {
            qpNote("item info",e);
            qpInfoClose();
        }
    }
    private static function qpInfoCloseClick(e:MouseEvent) : void
    {
        qpInfoClose();
    }
    private static function qpInfoClose() : void
    {
        try
        {
            if(qpInfo != null && qpInfo.parent != null)
            {
                qpInfo.parent.removeChild(qpInfo);
            }
        }
        catch(e:Error)
        {
            qpNote("item close",e);
        }
        qpInfo = null;
        qpInfoItem = null;
    }
    private static function qpInfoPreview(e:MouseEvent) : void
    {
        var game:* = Main.instance.getGame();
        var it:* = qpInfoItem;
        var prev:*;
        var cls:Class;
        var p:*;
        try
        {
            if(it == null || qpEat)
            {
                return;
            }
            qpInfoClose();
            prev = game.ui.getChildByName("qRewardPrev");
            if(prev != null)
            {
                prev.fClose();
            }
            cls = qpClass("liteAssets.draw.qRewardPrev") as Class;
            p = game.ui.addChild(new cls(it));
            p.world = game.world;
            p.rootClass = game;
            p.open();
        }
        catch(err:Error)
        {
            qpNote("preview",err);
        }
    }
    private static function qpBuildDetail(game:*) : void
    {
        var w:* = game.world;
        var q:* = qpSel != "" ? w.questTree[qpSel] : null;
        var keepY:Number = qpSel == qpDetFor ? qpDetBox.y : 0;
        var dw:Number = qpDetW - 14;
        var y:Number = 0;
        var tf:TextField;
        var why:String;
        var desc:String;
        var tag:String;
        var tagColor:uint;
        var right:Number;
        var gb:Sprite;
        var pin:Sprite;
        var mem:DisplayObject;
        var nx:Number;
        var headB:Number = 0;
        var top:Number;
        var leftW:Number;
        var leftR:Number;
        qpClearCards();
        qpClear(qpDetBox);
        qpDetFor = qpSel;
        qpCan = false;
        qpMax = 0;
        qpEquipped = false;
        if(q == null)
        {
            tf = qpTf(qpMode == "g" ? "Pick a quest giver on the left, or Pinned for your pinned quests." : "Pick a quest from the list.",15,0xBBBBBB,false,dw);
            tf.x = 4;
            tf.y = 8;
            qpDetBox.addChild(tf);
            qpBoxH[qpDetBox].ch = 40;
            qpScrollTo(qpDetBox,0);
            qpButtons(game,null);
            return;
        }
        if(q.status != "c")
        {
            qpChoice = -1;
        }
        qpTurnState(game,q);
        right = dw;
        gb = qpDetGiver(q);
        if(gb != null)
        {
            gb.x = dw - 120;
            qpDetBox.addChild(gb);
            right = gb.x - 10;
            headB = gb.height + 6;
        }
        nx = 2;
        if(int(q.bUpg) == 1)
        {
            mem = qpMemberBadge(28);
            mem.x = 2;
            mem.y = 1;
            qpDetBox.addChild(mem);
            nx = 34;
        }
        pin = qpPinButton(qpPinFind(String(q.QuestID)) != null);
        top = y;
        leftW = Math.max(120,right - pin.width - 24);
        tf = qpQuestTitle(String(q.sName),leftW - nx);
        tf.x = nx;
        tf.y = y;
        qpDetBox.addChild(tf);
        leftR = tf.x + Math.min(tf.width,tf.textWidth + 6);
        y += Math.max(tf.height,nx > 2 ? 30 : 0) + 2;
        if(q.status == "c")
        {
            tag = "Complete! Ready to turn in.";
            tagColor = 0x9BE35A;
        }
        else if(q.status != null)
        {
            tag = "In progress";
            tagColor = 0xB4B4B4;
        }
        else
        {
            tag = "Not accepted yet";
            tagColor = 0xE8B84A;
        }
        if(q.sTyp != null && String(q.sTyp) != "")
        {
            tag = String(q.sTyp) + ", " + tag;
        }
        tf = qpTf(tag,13,tagColor,true,leftW - 2);
        tf.x = 2;
        tf.y = y;
        qpDetBox.addChild(tf);
        leftR = Math.max(leftR,tf.x + tf.textWidth + 6);
        y += tf.height + 2;
        pin.x = Math.round(leftR + Math.max(8,(right - leftR - pin.width) / 2));
        pin.y = Math.round(top + Math.max(0,(y - top - pin.height) / 2));
        qpDetBox.addChild(pin);
        y = Math.max(y,pin.y + pin.height + 2);
        why = q.status == null ? qpWhy(game,q) : "";
        if(why != "")
        {
            tf = qpTf(why,13,0xFF6655,true,right - 2);
            tf.x = 2;
            tf.y = y;
            qpDetBox.addChild(tf);
            y += tf.height + 2;
        }
        desc = q.sDesc != null ? String(q.sDesc) : "";
        if(q.status == "c" && qpIdList(qpFrameMc.tIDs).indexOf(String(q.QuestID)) >= 0 && q.sEndText != null && String(q.sEndText) != "")
        {
            desc = String(q.sEndText);
        }
        y += 4;
        y = qpDescFlow(desc,y,dw,right,headB);
        y += 8;
        if(q.turnin != null && q.turnin.length > 0)
        {
            y = qpHeader("ITEMS REQUIRED",y,dw);
            y = qpReqRows(game,q,q.turnin,y,dw);
        }
        if(q.status == null && q.reqd != null && q.reqd.length > 0)
        {
            y = qpHeader("NEEDED TO ACCEPT",y,dw);
            y = qpReqRows(game,q,q.reqd,y,dw);
        }
        y = qpHeader("REWARDS",y,dw);
        y = qpCurrency(game,q,y,dw);
        y = qpItemRewards(game,q,y,dw);
        qpBoxH[qpDetBox].ch = y + 10;
        qpScrollTo(qpDetBox,keepY);
        qpButtons(game,q);
    }
    private static function qpDescFlow(desc:String, y:Number, dw:Number, right:Number, headB:Number) : Number
    {
        var tf:TextField;
        var top:Number = 2;
        var i:int = 0;
        var off:int;
        if(y < headB && right < dw && desc != "")
        {
            tf = qpTf(desc,14,0xE6DCC8,false,right - 2);
            while(i < tf.numLines && y + top < headB)
            {
                top += tf.getLineMetrics(i).height;
                i++;
            }
            if(i < tf.numLines)
            {
                off = tf.getLineOffset(i);
                tf = qpTf(desc.substr(0,off).replace(new RegExp("\\s+$"),""),14,0xE6DCC8,false,right - 2);
                desc = desc.substr(off).replace(new RegExp("^\\s+"),"");
            }
            else
            {
                desc = "";
            }
            tf.x = 2;
            tf.y = y;
            qpDetBox.addChild(tf);
            y += tf.height;
            if(desc == "")
            {
                return Math.max(y,headB);
            }
        }
        y = Math.max(y,headB);
        tf = qpTf(desc,14,0xE6DCC8,false,dw);
        tf.x = 2;
        tf.y = y;
        qpDetBox.addChild(tf);
        return y + tf.height;
    }
    private static function qpButton(text:String, style:String, w:Number, h:Number, fn:Function) : Sprite
    {
        var b:Sprite = new Sprite();
        var g:Graphics = b.graphics;
        var m:Matrix = new Matrix();
        var top:uint = 0x5A5A5A;
        var bot:uint = 0x333333;
        var edge:uint = 0x707070;
        var txt:uint = 0x9A9A9A;
        var grey:Boolean = style == "grey";
        var tf:TextField;
        if(style == "green")
        {
            top = 0x4DBA45;
            bot = 0x1B6A18;
            edge = 0xE6C25A;
            txt = 0xFFFFFF;
        }
        else if(style == "red")
        {
            top = 0xD42A20;
            bot = 0x780A06;
            edge = 0xE6C25A;
            txt = 0xFFFFFF;
        }
        else if(style == "gold")
        {
            top = 0xF6D365;
            bot = 0xB07A14;
            edge = 0xFFF1B0;
            txt = 0x3A2404;
        }
        m.createGradientBox(w,h,Math.PI / 2,0,0);
        g.lineStyle(2,0x2A1A08,1,true);
        g.beginGradientFill("linear",[top,bot],[1,1],[0,255],m);
        g.drawRoundRect(0,0,w,h,14,14);
        g.endFill();
        g.lineStyle(1.5,edge,grey ? 0.6 : 1,true);
        g.drawRoundRect(2,2,w - 4,h - 4,11,11);
        g.lineStyle();
        g.beginFill(0xFFFFFF,grey ? 0.05 : 0.16);
        g.drawRoundRect(4,4,w - 8,(h - 8) / 2,8,8);
        g.endFill();
        tf = qpTf(text,h >= 36 ? 16 : 14,txt,true);
        tf.name = "label";
        if(!grey && style != "gold")
        {
            tf.filters = [new DropShadowFilter(1,45,0,0.7,2,2,1,1)];
        }
        tf.x = Math.round((w - tf.width) / 2);
        tf.y = Math.round((h - tf.height) / 2) - 1;
        tf.autoSize = TextFieldAutoSize.CENTER;
        b.addChild(tf);
        b.mouseChildren = false;
        if(fn != null)
        {
            b.buttonMode = true;
            b.useHandCursor = true;
            b.addEventListener(MouseEvent.CLICK,fn,false,0,true);
            b.addEventListener(MouseEvent.MOUSE_DOWN,qpBtnPress,false,0,true);
            b.addEventListener(MouseEvent.MOUSE_UP,qpBtnRelease,false,0,true);
            b.addEventListener(MouseEvent.ROLL_OUT,qpBtnRelease,false,0,true);
        }
        return b;
    }
    private static function qpBtnPress(e:MouseEvent) : void
    {
        (e.currentTarget as Sprite).transform.colorTransform = new ColorTransform(0.78,0.78,0.78);
    }
    private static function qpBtnRelease(e:MouseEvent) : void
    {
        (e.currentTarget as Sprite).transform.colorTransform = new ColorTransform();
    }
    private static function qpButtons(game:*, q:*) : void
    {
        var bh:Number = 40;
        var b:Sprite;
        var t:Sprite;
        var hint:String = "";
        var label:TextField;
        var ht:TextField;
        var needChoice:Boolean;
        var turnOk:Boolean;
        var left:Number = 0;
        var right:Number = qpDetW;
        qpKillStep();
        qpClear(qpBtnRow);
        qpJobUi = null;
        if(qpJob != null || qpJobMsg != "")
        {
            qpJobPanel();
            return;
        }
        if(q == null)
        {
            return;
        }
        if(q.status == null)
        {
            b = qpButton("Accept","red",140,bh,qpAcceptClick);
            b.x = right - 140;
            qpBtnRow.addChild(b);
            right = b.x - 12;
            hint = qpWhy(game,q);
        }
        else
        {
            needChoice = q.oRewards != null && q.oRewards.itemsC != null && qpChoice == -1;
            turnOk = qpCan && qpWait == 0 && !needChoice;
            t = qpButton("Turn In",turnOk ? "green" : "grey",150,bh,turnOk ? qpTurnInClick : null);
            t.x = right - 150;
            qpBtnRow.addChild(t);
            right = t.x - 10;
            b = qpButton("Abandon","red",120,bh,qpAbandonClick);
            b.x = 0;
            qpBtnRow.addChild(b);
            left = 132;
            if(turnOk && q.sField == null && int(q.bOnce) == 0 && qpMax > 1)
            {
                label = t.getChildByName("label") as TextField;
                qpMakeStep(qpMax,label,right,right - left);
            }
            if(qpWait > 0)
            {
                hint = "Turning in...";
            }
            else if(q.status != "c")
            {
                hint = "Collect the required items first.";
            }
            else if(qpEquipped)
            {
                hint = "Unequip the required items to turn in.";
            }
            else if(!qpCan)
            {
                hint = "Collect the required items first.";
            }
            else if(needChoice)
            {
                hint = "Choose a reward above first.";
            }
        }
        if(hint != "" && right - left > 60)
        {
            ht = qpTf(hint,13,q.status == null ? 0xFF6655 : 0xD8C8A0,false,right - left);
            ht.x = left;
            ht.y = Math.round((bh - ht.height) / 2);
            if(ht.y < 0)
            {
                ht.y = 0;
            }
            qpBtnRow.addChild(ht);
        }
    }
    private static function qpMakeStep(max:int, label:TextField, rightEdge:Number, room:Number) : void
    {
        var cls:Class = null;
        var b:Sprite;
        var x:Number = 0;
        var tf:TextField;
        try
        {
            cls = qpClass("liteAssets.mobile.TurnInStepper") as Class;
        }
        catch(e0:Error)
        {
            qpNote("TurnInStepper",e0);
            cls = null;
        }
        if(cls != null)
        {
            try
            {
                qpStep = new cls(max,label,room);
                qpStep.x = Math.round(rightEdge - qpStep.width);
                qpStep.y = Math.round((40 - qpStep.height) / 2);
                qpBtnRow.addChild(qpStep);
                return;
            }
            catch(e1:Error)
            {
                qpNote("stepper",e1);
                qpStep = null;
            }
        }
        qpStepVal = 1;
        qpStepMax = max;
        qpStepLabel = label;
        qpStepBox = new Sprite();
        b = qpButton("-","red",34,34,qpStepMinus);
        qpStepBox.addChild(b);
        x = 38;
        tf = qpTf("1",16,0xFFFFFF,true);
        tf.name = "val";
        tf.x = x + 4;
        tf.y = 7;
        qpStepBox.addChild(tf);
        x += 40;
        b = qpButton("+","red",34,34,qpStepPlus);
        b.x = x;
        qpStepBox.addChild(b);
        x += 38;
        b = qpButton("Max","red",52,34,qpStepAll);
        b.x = x;
        qpStepBox.addChild(b);
        qpStepBox.x = Math.round(rightEdge - qpStepBox.width);
        qpStepBox.y = 3;
        qpBtnRow.addChild(qpStepBox);
    }
    private static function qpStepSet(v:int) : void
    {
        var tf:TextField;
        qpStepVal = Math.max(1,Math.min(qpStepMax,v));
        try
        {
            tf = qpStepBox.getChildByName("val") as TextField;
            tf.text = String(qpStepVal);
            if(qpStepLabel != null)
            {
                qpStepLabel.text = qpStepVal > 1 ? "Turn In " + String.fromCharCode(215) + qpStepVal : "Turn In";
            }
        }
        catch(e:Error)
        {
            qpNote("step set",e);
        }
    }
    private static function qpStepMinus(e:MouseEvent) : void
    {
        qpStepSet(qpStepVal - 1);
    }
    private static function qpStepPlus(e:MouseEvent) : void
    {
        qpStepSet(qpStepVal + 1);
    }
    private static function qpStepAll(e:MouseEvent) : void
    {
        qpStepSet(qpStepMax);
    }
    private static function qpKillStep() : void
    {
        if(qpStep != null)
        {
            try
            {
                qpStep.destroy();
            }
            catch(e:Error)
            {
                qpNote("stepper destroy",e);
                if(qpStep.parent != null)
                {
                    qpStep.parent.removeChild(qpStep);
                }
            }
        }
        qpStep = null;
        if(qpStepBox != null && qpStepBox.parent != null)
        {
            qpStepBox.parent.removeChild(qpStepBox);
        }
        qpStepBox = null;
        qpStepLabel = null;
    }
    private static function qpClearCards() : void
    {
        var c:*;
        for each(c in qpCards)
        {
            try
            {
                c.destroy();
            }
            catch(e:Error)
            {
                qpNote("card destroy",e);
                if(c.parent != null)
                {
                    c.parent.removeChild(c);
                }
            }
        }
        qpCards = [];
    }
    private static function qpTick(e:Event) : void
    {
        var t:int = getTimer();
        var c:*;
        if(qpJob != null)
        {
            qpJobStep();
        }
        else if(qpJobMsg != "" && t > qpJobMsgT)
        {
            qpJobMsg = "";
            qpSig = "";
        }
        if(qpPress != null)
        {
            qpPressTick();
        }
        if(qpReorder != null)
        {
            try
            {
                qpReorderMove();
                qpReorderSlide(qpReorder);
            }
            catch(e1:Error)
            {
                qpNote("reorder move",e1);
            }
        }
        else if(qpDropAnim != null)
        {
            try
            {
                qpDropTick();
            }
            catch(e2:Error)
            {
                qpNote("reorder drop",e2);
                qpDropAnim = null;
                qpSig = "";
            }
        }
        if(qpFlash != null)
        {
            try
            {
                qpFlashTick();
            }
            catch(e3:Error)
            {
                qpNote("reorder flash",e3);
                qpFlash = null;
            }
        }
        if(qpConfirmLayer != null)
        {
            qpConfirmTick();
        }
        if(!qpCardsTick || qpCards.length == 0)
        {
            return;
        }
        try
        {
            for each(c in qpCards)
            {
                c.tick(t);
            }
        }
        catch(err:Error)
        {
            qpNote("card tick",err);
            qpCardsTick = false;
        }
    }
    private static function qpAcceptClick(e:MouseEvent) : void
    {
        var game:* = Main.instance.getGame();
        var w:*;
        var q:*;
        var why:String;
        try
        {
            w = game.world;
            q = w.questTree[qpSel];
            if(q == null || q.status != null)
            {
                return;
            }
            if(q.hasOwnProperty("sMeta") && q.sMeta != null && String(q.sMeta).indexOf("EmailConfirm") != -1 && int(w.myAvatar.objData.intActivationFlag) < 5)
            {
                game.MsgBox.notify("Confirmed Contact Email Address Required");
                return;
            }
            why = qpWhy(game,q);
            if(why != "")
            {
                game.MsgBox.notify(why);
                return;
            }
            if(!w.coolDown("acceptQuest"))
            {
                return;
            }
            qpKeepT = getTimer() + 6000;
            w.acceptQuest(int(q.QuestID));
            qpPoll(game,true);
        }
        catch(err:Error)
        {
            qpNote("accept",err);
        }
    }
    private static function qpAbandonClick(e:MouseEvent) : void
    {
        var game:* = Main.instance.getGame();
        var q:*;
        try
        {
            q = game.world.questTree[qpSel];
            if(q == null || q.status == null)
            {
                return;
            }
            qpKeepT = getTimer() + 6000;
            game.world.abandonQuest(int(q.QuestID));
            qpChoice = -1;
            qpPoll(game,true);
        }
        catch(err:Error)
        {
            qpNote("abandon",err);
        }
    }
    private static function qpTurnInClick(e:MouseEvent) : void
    {
        var game:* = Main.instance.getGame();
        var w:*;
        var q:*;
        var qty:int = 1;
        try
        {
            w = game.world;
            q = w.questTree[qpSel];
            if(q == null || !qpCan || qpWait > 0)
            {
                return;
            }
            if(!w.coolDown("tryQuestComplete"))
            {
                return;
            }
            if(!w.canTurnInQuest(int(q.QuestID)))
            {
                return;
            }
            if(q.oRewards != null && q.oRewards.itemsC != null && qpChoice == -1)
            {
                game.addUpdate("Please choose a reward before turning the quest in!");
                return;
            }
            if(qpStep != null)
            {
                qty = int(qpStep.value);
            }
            else if(qpStepBox != null)
            {
                qty = qpStepVal;
            }
            qty = Math.max(1,Math.min(qty,Math.max(1,qpMax)));
            qpKeepT = getTimer() + 6000;
            w.tryQuestComplete(int(q.QuestID),qpChoice,false,qty);
            qpWait = getTimer() + 4000;
            qpButtons(game,q);
        }
        catch(err:Error)
        {
            qpNote("turn in",err);
        }
    }
    private static function qpViewKey() : String
    {
        return qpTab + ":" + qpLevel;
    }
    private static function qpRecordGiver(game:*, sids:Array, tids:Array) : String
    {
        var w:* = game.world;
        var name:String = qpGiverName;
        var map:String = "";
        var key:String;
        var g:Object = null;
        var i:int;
        var s:String;
        if(w != null && w.strMapName != null)
        {
            map = String(w.strMapName);
        }
        key = name != "" ? "n:" + qpNameKey(name) + "@" + map.toLowerCase() : "m:" + map.toLowerCase();
        for(i = 0; i < qpGivers.length; i++)
        {
            if(qpGivers[i].k == key)
            {
                g = qpGivers[i];
                qpGivers.splice(i,1);
                break;
            }
        }
        if(g == null)
        {
            g = {
                "k":key,
                "n":(name != "" ? name : (map != "" ? map.charAt(0).toUpperCase() + map.substr(1) + " quests" : "Quests")),
                "map":map,
                "ids":[],
                "t":[],
                "bd":null
            };
        }
        if(qpGiverPic != null)
        {
            g.bd = qpGiverPic;
        }
        g.ids = sids.concat();
        g.t = tids.concat();
        for each(s in sids)
        {
            qpQGiver[s] = key;
            qpAsked[s] = getTimer();
        }
        for each(s in tids)
        {
            if(qpQGiver[s] == null)
            {
                qpQGiver[s] = key;
            }
        }
        qpGivers.unshift(g);
        if(qpGivers.length > 30)
        {
            qpGivers.length = 30;
        }
        qpGiverKey = key;
        return key;
    }
    private static function qpGiverEntry(key:String) : Object
    {
        var g:Object;
        for each(g in qpGivers)
        {
            if(g.k == key)
            {
                return g;
            }
        }
        return null;
    }
    private static function qpEnter(game:*, q:*, keep:Boolean, keepSel:String) : void
    {
        var sids:Array = qpIdList(q.sIDs);
        var key:String = "";
        qpGiverKey = "";
        try
        {
            qpPrefsLoad(game);
            if(sids.length > 0)
            {
                key = qpRecordGiver(game,sids,qpIdList(q.tIDs));
            }
        }
        catch(e:Error)
        {
            qpNote("enter",e);
        }
        if(keep && (key == "" || key == qpLevel))
        {
            qpSel = keepSel;
            return;
        }
        qpSelMode = false;
        qpPicked = {};
        qpScrollMem = {};
        if(key != "")
        {
            qpTab = "l";
            qpLevel = key;
        }
        else
        {
            qpTab = "p";
            qpLevel = "";
        }
    }
    private static function qpPrefsLoad(game:*) : Object
    {
        var who:String = "";
        var all:*;
        try
        {
            who = String(game.world.myAvatar.objData.strUsername).toLowerCase();
        }
        catch(e:Error)
        {
            qpNote("prefs name",e);
            who = "";
        }
        if(who == "" || who == "null" || who == "undefined")
        {
            if(qpPrefs == null)
            {
                qpPrefs = {
                    "order":{},
                    "pins":[]
                };
            }
            return qpPrefs;
        }
        if(qpPrefs != null && qpPrefsFor == who)
        {
            return qpPrefs;
        }
        qpPrefsFor = who;
        qpPrefs = null;
        try
        {
            all = game.litePreference.data[QP_PREF_KEY];
            if(all != null && all[who] != null)
            {
                qpPrefs = all[who];
            }
        }
        catch(e2:Error)
        {
            qpNote("prefs load",e2);
        }
        if(qpPrefs == null)
        {
            qpPrefs = {};
        }
        if(qpPrefs.order == null)
        {
            qpPrefs.order = {};
        }
        if(!(qpPrefs.pins is Array))
        {
            qpPrefs.pins = [];
        }
        return qpPrefs;
    }
    private static function qpPrefsSave(game:*) : void
    {
        var all:*;
        if(qpPrefsFor == "" || qpPrefs == null)
        {
            return;
        }
        try
        {
            all = game.litePreference.data[QP_PREF_KEY];
            if(all == null || typeof all != "object")
            {
                all = {};
                game.litePreference.data[QP_PREF_KEY] = all;
            }
            all[qpPrefsFor] = qpPrefs;
            game.litePreference.flush();
        }
        catch(e:Error)
        {
            qpNote("prefs save",e);
        }
    }
    private static function qpPinList() : Array
    {
        return qpPrefs != null && qpPrefs.pins is Array ? qpPrefs.pins as Array : [];
    }
    private static function qpPinFind(id:String) : Object
    {
        var p:Object;
        for each(p in qpPinList())
        {
            if(String(p.id) == id)
            {
                return p;
            }
        }
        return null;
    }
    private static function qpViewIds(game:*) : Array
    {
        var w:* = game.world;
        var ids:Array = [];
        var k:*;
        var o:*;
        var g:Object;
        var s:String;
        var p:Object;
        if(qpTab == "p")
        {
            for(k in w.questTree)
            {
                o = w.questTree[k];
                if(o != null && o.status != null)
                {
                    ids.push(String(k));
                }
            }
            return ids;
        }
        if(qpLevel == "")
        {
            return ids;
        }
        if(qpLevel == "pin")
        {
            for each(p in qpPinList())
            {
                ids.push(String(p.id));
            }
        }
        else
        {
            g = qpGiverEntry(qpLevel);
            if(g == null)
            {
                qpLevel = "";
                return ids;
            }
            ids = (g.ids as Array).concat();
            for each(s in g.t)
            {
                if(ids.indexOf(s) < 0 && w.isQuestInProgress(int(s)))
                {
                    ids.push(s);
                }
            }
        }
        qpLoad(w,ids);
        return ids;
    }
    private static function qpLoad(w:*, ids:Array) : void
    {
        var miss:Array = [];
        var s:String;
        var now:int = getTimer();
        for each(s in ids)
        {
            if(w.questTree[s] == null && (qpAsked[s] == null || now - int(qpAsked[s]) > 10000))
            {
                qpAsked[s] = now;
                miss.push(s);
            }
        }
        if(miss.length == 0)
        {
            return;
        }
        try
        {
            w.getQuests(miss);
            qpReloadT = getTimer() + 5000;
            qpKeepT = getTimer() + 6000;
        }
        catch(e:Error)
        {
            qpNote("load quests",e);
        }
    }
    private static function qpApplyOrder(game:*, list:Array, key:String) : Array
    {
        var prefs:Object = qpPrefsLoad(game);
        var ord:Array = prefs.order[key] is Array ? prefs.order[key] as Array : null;
        var rows:Array = [];
        var out:Array = [];
        var i:int;
        var ix:int;
        var r:Object;
        if(ord == null || ord.length == 0)
        {
            return list;
        }
        for(i = 0; i < list.length; i++)
        {
            ix = ord.indexOf(String(list[i].QuestID));
            rows.push({
                "o":list[i],
                "k":(ix >= 0 ? ix : 100000 + i)
            });
        }
        rows.sortOn("k",Array.NUMERIC);
        for each(r in rows)
        {
            out.push(r.o);
        }
        return out;
    }
    private static function qpGiverOrder(game:*) : Array
    {
        var prefs:Object = qpPrefsLoad(game);
        var ord:Array = prefs.order.g is Array ? prefs.order.g as Array : null;
        var rows:Array = [];
        var out:Array = [];
        var i:int;
        var ix:int;
        var r:Object;
        if(ord == null || ord.length == 0)
        {
            return qpGivers.concat();
        }
        for(i = 0; i < qpGivers.length; i++)
        {
            ix = ord.indexOf(qpNameKey(String(qpGivers[i].n)));
            rows.push({
                "o":qpGivers[i],
                "k":(ix >= 0 ? ix : -100000 + i)
            });
        }
        rows.sortOn("k",Array.NUMERIC);
        for each(r in rows)
        {
            out.push(r.o);
        }
        return out;
    }
    private static function qpSaveGiverOrder(game:*) : void
    {
        var prefs:Object = qpPrefsLoad(game);
        var old:Array = prefs.order.g is Array ? prefs.order.g as Array : [];
        var out:Array = [];
        var g:Object;
        var s:*;
        var n:String;
        for each(g in qpShownGivers)
        {
            n = qpNameKey(String(g.n));
            if(out.indexOf(n) < 0)
            {
                out.push(n);
            }
        }
        for each(s in old)
        {
            if(out.indexOf(String(s)) < 0)
            {
                out.push(String(s));
            }
        }
        if(out.length > 100)
        {
            out.length = 100;
        }
        prefs.order.g = out;
        qpPrefsSave(game);
    }
    private static function qpSaveOrder(game:*, key:String) : void
    {
        var prefs:Object = qpPrefsLoad(game);
        var old:Array = prefs.order[key] is Array ? prefs.order[key] as Array : [];
        var out:Array = [];
        var o:*;
        var s:*;
        for each(o in qpShown)
        {
            out.push(String(o.QuestID));
        }
        for each(s in old)
        {
            if(out.indexOf(String(s)) < 0)
            {
                out.push(String(s));
            }
        }
        if(out.length > 300)
        {
            out.length = 300;
        }
        prefs.order[key] = out;
        qpPrefsSave(game);
    }
    private static function qpTabsBuild() : void
    {
        var w:Number = Math.floor((qpListW - 6) / 2);
        var line:Shape = new Shape();
        qpClear(qpTabBar);
        line.graphics.lineStyle(2,QP_TRIM,0.8);
        line.graphics.moveTo(0,35);
        line.graphics.lineTo(qpListW,35);
        qpTabBar.addChild(line);
        qpTabBar.addChild(qpTabBtn("Loaded",0x6CC4FF,"l",w,0));
        qpTabBar.addChild(qpTabBtn("In Progress",0x8BE05A,"p",w,qpListW - w));
    }
    private static function qpTabBtn(label:String, color:uint, tab:String, w:Number, x:Number) : Sprite
    {
        var b:Sprite = new Sprite();
        var g:Graphics = b.graphics;
        var on:Boolean = qpTab == tab;
        var m:Matrix = new Matrix();
        var h:Number = 34;
        var tf:TextField;
        m.createGradientBox(w,h,Math.PI / 2,0,0);
        g.lineStyle(on ? 2 : 1,on ? QP_TRIM : 0x555555,1,true);
        g.beginGradientFill("linear",on ? [0x7A1410,0x420807] : [0x3A3A3A,0x1E1E1E],[1,1],[0,255],m);
        g.drawRoundRect(0,0,w,h + 6,12,12);
        g.endFill();
        g.lineStyle();
        g.beginFill(0xFFFFFF,on ? 0.14 : 0.06);
        g.drawRoundRect(3,3,w - 6,(h - 6) / 2,8,8);
        g.endFill();
        tf = qpTf(label,16,color,true);
        qpFit(tf,w - 12);
        tf.x = Math.round((w - tf.width) / 2);
        tf.y = Math.round((h - tf.height) / 2);
        tf.filters = [new DropShadowFilter(1,45,0,1,2,2,2)];
        b.addChild(tf);
        b.x = x;
        b.name = tab;
        b.buttonMode = true;
        b.useHandCursor = true;
        b.mouseChildren = false;
        b.scrollRect = new Rectangle(0,0,w,h + 1);
        if(!on)
        {
            b.alpha = 0.85;
        }
        b.addEventListener(MouseEvent.CLICK,qpTabClick,false,0,true);
        return b;
    }
    private static function qpTabClick(e:MouseEvent) : void
    {
        var tab:String;
        try
        {
            if(qpJob != null)
            {
                return;
            }
            tab = String((e.currentTarget as Sprite).name);
            if(tab == qpTab)
            {
                if(tab == "l" && qpLevel != "")
                {
                    qpGoLevel("");
                }
                return;
            }
            qpScrollMem[qpViewKey()] = qpListBox.y;
            qpTab = tab;
            qpSelMode = false;
            qpPicked = {};
            qpSel = "";
            qpListBox.y = qpScrollMem[qpViewKey()] != null ? Number(qpScrollMem[qpViewKey()]) : 0;
            qpSig = "";
            qpPoll(Main.instance.getGame(),true);
        }
        catch(err:Error)
        {
            qpNote("tab",err);
        }
    }
    private static function qpGoLevel(level:String) : void
    {
        qpScrollMem[qpViewKey()] = qpListBox.y;
        qpLevel = level;
        qpSelMode = false;
        qpPicked = {};
        qpSel = "";
        qpListBox.y = qpScrollMem[qpViewKey()] != null ? Number(qpScrollMem[qpViewKey()]) : 0;
        qpSig = "";
        qpPoll(Main.instance.getGame(),true);
    }
    private static function qpGiverRows(game:*, rw:Number) : Number
    {
        var y:Number = 0;
        var pins:Array = qpPinList();
        var g:Object;
        var row:Sprite;
        var tf:TextField;
        var list:Array = qpGiverOrder(game);
        if(pins.length > 0)
        {
            row = qpGiverRow("pin","Pinned",null,pins.length,rw,true);
            row.y = y;
            qpListBox.addChild(row);
            y += QP_GIVER_H;
        }
        qpListTop = y;
        qpShownGivers = list;
        for each(g in list)
        {
            row = qpGiverRow(String(g.k),String(g.n),g.bd as BitmapData,(g.ids as Array).length,rw,false);
            row.y = y;
            qpListBox.addChild(row);
            y += QP_GIVER_H;
        }
        if(y == 0)
        {
            tf = qpTf("Talk to a quest giver to load quests here. Every giver you open this session is listed, and pinned quests stay after you log out.",14,0xDDDDDD,false,rw - 16);
            tf.x = 10;
            tf.y = 12;
            qpListBox.addChild(tf);
            y = tf.height + 24;
        }
        return y;
    }
    private static function qpGiverRow(key:String, name:String, bd:BitmapData, n:int, rw:Number, pin:Boolean) : Sprite
    {
        var row:Sprite = new Sprite();
        var g:Graphics = row.graphics;
        var h:Number = QP_GIVER_H - 4;
        var slot:Sprite = qpSlot(QP_GOLD,44);
        var pic:Bitmap;
        var tf:TextField;
        var sub:TextField;
        var mark:Shape;
        var icon:Shape;
        row.buttonMode = true;
        row.useHandCursor = true;
        row.mouseChildren = false;
        g.lineStyle(1,0x404040,1,true);
        g.beginFill(0x222222,0.92);
        g.drawRoundRect(4,2,rw - 4,h,10,10);
        g.endFill();
        g.lineStyle(2,QP_TRIM,1,true);
        g.moveTo(rw - 18,2 + h / 2 - 7);
        g.lineTo(rw - 11,2 + h / 2);
        g.lineTo(rw - 18,2 + h / 2 + 7);
        g.lineStyle();
        if(!pin)
        {
            qpGripDraw(g,rw - 48,2 + h / 2);
            qpGripX[row] = rw - 58;
        }
        slot.x = 9;
        slot.y = Math.round(2 + (h - 44) / 2);
        row.addChild(slot);
        if(bd != null)
        {
            pic = new Bitmap(bd,"auto",true);
            pic.width = 40;
            pic.height = 40;
            pic.x = slot.x + 2;
            pic.y = slot.y + 2;
            row.addChild(pic);
        }
        else if(pin)
        {
            icon = new Shape();
            qpPinDraw(icon.graphics,slot.x + 22,slot.y + 22,1.8);
            row.addChild(icon);
        }
        else
        {
            tf = qpTf("!",26,QP_GOLD,true);
            tf.x = Math.round(slot.x + (44 - tf.width) / 2);
            tf.y = Math.round(slot.y + (44 - tf.height) / 2);
            row.addChild(tf);
        }
        tf = qpTf(name,16,pin ? QP_GOLD : 0xFFFFFF,true);
        qpFit(tf,rw - 60 - (pin ? 30 : 84));
        tf.x = 60;
        tf.y = 5;
        row.addChild(tf);
        if(!pin)
        {
            mark = qpGiverMark();
            mark.x = Math.round(tf.x + tf.width + 12);
            mark.y = Math.round(tf.y + tf.height / 2);
            row.addChild(mark);
        }
        sub = qpTf(n + (n == 1 ? " quest" : " quests"),13,0xB4B4B4,false);
        sub.x = 60;
        sub.y = 29;
        row.addChild(sub);
        row.addEventListener(MouseEvent.CLICK,qpGiverClick,false,0,true);
        qpRowGiver[row] = key;
        return row;
    }
    private static function qpGiverMark() : Shape
    {
        var s:Shape = new Shape();
        var g:Graphics = s.graphics;
        g.lineStyle(1.5,0x5A3A08,1,true);
        g.beginFill(0xF2C230,1);
        g.drawCircle(0,0,9);
        g.endFill();
        g.lineStyle(3,0x3A2404,1,true);
        g.moveTo(0,-5);
        g.lineTo(0,1);
        g.lineStyle();
        g.beginFill(0x3A2404,1);
        g.drawCircle(0,5,1.6);
        g.endFill();
        return s;
    }
    private static function qpPinDraw(g:Graphics, cx:Number, cy:Number, k:Number) : void
    {
        g.lineStyle(1.6 * k,0xD8D8D8,1,true);
        g.moveTo(cx,cy + 1 * k);
        g.lineTo(cx,cy + 9 * k);
        g.lineStyle(Math.max(1,k),0x5A3A08,1,true);
        g.beginFill(0xF2C230,1);
        g.drawEllipse(cx - 6 * k,cy - 2.5 * k,12 * k,3.5 * k);
        g.endFill();
        g.beginFill(0xE0A82A,1);
        g.moveTo(cx - 2.6 * k,cy - 6 * k);
        g.lineTo(cx + 2.6 * k,cy - 6 * k);
        g.lineTo(cx + 3.2 * k,cy - 1.2 * k);
        g.lineTo(cx - 3.2 * k,cy - 1.2 * k);
        g.lineTo(cx - 2.6 * k,cy - 6 * k);
        g.endFill();
        g.beginFill(0xF2C230,1);
        g.drawRoundRect(cx - 4.5 * k,cy - 9 * k,9 * k,3.4 * k,2 * k,2 * k);
        g.endFill();
        g.lineStyle(Math.max(1,0.8 * k),0xFFF1B0,0.9,true);
        g.moveTo(cx - 1.4 * k,cy - 5.4 * k);
        g.lineTo(cx - 1.8 * k,cy - 2 * k);
        g.lineStyle();
    }
    private static function qpPinButton(on:Boolean) : Sprite
    {
        var w:Number = 128;
        var h:Number = 30;
        var b:Sprite = qpButton(on ? "Pinned" : "Pin Quest",on ? "gold" : "red",w,h,qpPinClick);
        var icon:Shape = new Shape();
        var tf:TextField = b.getChildByName("label") as TextField;
        qpPinDraw(icon.graphics,20,h / 2,1);
        b.addChild(icon);
        if(tf != null)
        {
            tf.x = Math.round(36 + (w - 40 - tf.width) / 2);
        }
        return b;
    }
    private static function qpMemberBadge(size:Number) : DisplayObject
    {
        var c:Class;
        var src:*;
        var mc:DisplayObject;
        var r:Rectangle;
        var m:Matrix;
        var bmp:Bitmap;
        var s:Shape;
        if(!qpMemberTried)
        {
            qpMemberTried = true;
            try
            {
                c = Main.instance.getGame().loaderInfo.applicationDomain.getDefinition("LPFFrameItemPreview") as Class;
                src = new c();
                mc = src.mcUpgrade as DisplayObject;
                mc.visible = true;
                r = mc.getBounds(mc);
                if(r.width >= 2 && r.height >= 2)
                {
                    m = new Matrix();
                    m.translate(-r.x,-r.y);
                    m.scale(64 / r.width,64 / r.height);
                    qpMemberBd = new BitmapData(64,64,true,0);
                    qpMemberBd.draw(mc,m,null,null,null,true);
                }
            }
            catch(err:Error)
            {
                qpNote("member badge",err);
                qpMemberBd = null;
            }
        }
        if(qpMemberBd != null)
        {
            bmp = new Bitmap(qpMemberBd,"auto",true);
            bmp.width = size;
            bmp.height = size;
            return bmp;
        }
        s = new Shape();
        s.graphics.lineStyle(2,0x5A3A08,1,true);
        s.graphics.beginFill(0x1E1E1E,1);
        s.graphics.drawCircle(size / 2,size / 2,size / 2 - 1);
        s.graphics.endFill();
        s.graphics.lineStyle(2,QP_GOLD,1,true);
        s.graphics.drawCircle(size / 2,size / 2,size / 2 - 4);
        s.graphics.lineStyle();
        return s;
    }
    private static function qpCheckBox(g:Graphics, x:Number, y:Number, on:Boolean) : void
    {
        g.lineStyle(1.5,QP_GOLD,1,true);
        g.beginFill(0x111111,1);
        g.drawRoundRect(x,y,22,22,6,6);
        g.endFill();
        if(on)
        {
            g.lineStyle(3,0x9BE35A,1,true);
            g.moveTo(x + 5,y + 11);
            g.lineTo(x + 9,y + 16);
            g.lineTo(x + 17,y + 6);
        }
        g.lineStyle();
    }
    private static function qpGiverClick(e:MouseEvent) : void
    {
        var key:*;
        try
        {
            if(qpEat || qpJob != null)
            {
                return;
            }
            key = qpRowGiver[e.currentTarget];
            if(key != null)
            {
                qpGoLevel(String(key));
            }
        }
        catch(err:Error)
        {
            qpNote("giver row",err);
        }
    }
    private static function qpBackRow(rw:Number) : Sprite
    {
        var row:Sprite = new Sprite();
        var g:Graphics = row.graphics;
        var h:Number = QP_BACK_H - 4;
        var tf:TextField;
        var nm:TextField;
        var entry:Object = qpLevel == "pin" ? null : qpGiverEntry(qpLevel);
        row.buttonMode = true;
        row.useHandCursor = true;
        row.mouseChildren = false;
        g.lineStyle(1,QP_TRIM,0.8,true);
        g.beginFill(0x1A1A1A,0.95);
        g.drawRoundRect(4,2,rw - 4,h,10,10);
        g.endFill();
        g.lineStyle(3,QP_GOLD,1,true);
        g.moveTo(21,2 + h / 2 - 7);
        g.lineTo(14,2 + h / 2);
        g.lineTo(21,2 + h / 2 + 7);
        g.lineStyle();
        tf = qpTf("Back",15,QP_GOLD,true);
        tf.x = 28;
        tf.y = Math.round(2 + (h - tf.height) / 2);
        row.addChild(tf);
        nm = qpTf(qpLevel == "pin" ? "Pinned" : (entry != null ? String(entry.n) : ""),13,0xB4B4B4,false);
        qpFit(nm,rw - tf.x - tf.width - 24);
        nm.x = Math.round(rw - 8 - nm.width);
        nm.y = Math.round(2 + (h - nm.height) / 2);
        row.addChild(nm);
        row.addEventListener(MouseEvent.CLICK,qpBackClick,false,0,true);
        return row;
    }
    private static function qpBackClick(e:MouseEvent) : void
    {
        try
        {
            if(qpEat || qpJob != null)
            {
                return;
            }
            qpGoLevel("");
        }
        catch(err:Error)
        {
            qpNote("back",err);
        }
    }
    private static function qpActBarBuild(game:*) : void
    {
        var w:* = game.world;
        var W:Number = qpListW - 12;
        var h:Number = 34;
        var b:Sprite;
        var x:Number;
        var bw:Number;
        var nAcc:int = 0;
        var nAb:int = 0;
        var nReady:int = 0;
        var nProg:int = 0;
        var k:*;
        var o:*;
        var s:String;
        var tf:TextField;
        qpClear(qpActBar);
        if(qpMode == "g")
        {
            qpActBar.addChild(qpHintStrip("Tap a giver to open it. Drag the gold grip to move it.",0,W,h));
            return;
        }
        for(k in w.questTree)
        {
            o = w.questTree[k];
            if(o != null && o.status != null)
            {
                nProg++;
                if(o.status == "c")
                {
                    nReady++;
                }
            }
        }
        for(s in qpPicked)
        {
            o = w.questTree[s];
            if(o != null)
            {
                if(o.status == null)
                {
                    nAcc++;
                }
                else
                {
                    nAb++;
                }
            }
        }
        b = qpButton(qpSelMode ? "Done" : "Select",qpSelMode ? "green" : "red",66,h,qpSelectClick);
        qpActBar.addChild(b);
        x = 72;
        bw = Math.floor((W - x - 6) / 2);
        if(qpSelMode)
        {
            b = qpButton("Accept (" + nAcc + ")",nAcc > 0 ? "green" : "grey",bw,h,nAcc > 0 ? qpAcceptPicked : null);
            b.x = x;
            qpActBar.addChild(b);
            b = qpButton("Abandon (" + nAb + ")",nAb > 0 ? "red" : "grey",bw,h,nAb > 0 ? qpAbandonPicked : null);
            b.x = x + bw + 6;
            qpActBar.addChild(b);
        }
        else if(qpTab == "p")
        {
            b = qpButton("Turn In All",nReady > 0 ? "green" : "grey",bw,h,nReady > 0 ? qpTurnInAll : null);
            b.x = x;
            qpActBar.addChild(b);
            b = qpButton("Abandon All",nProg > 0 ? "red" : "grey",bw,h,nProg > 0 ? qpAbandonAllClick : null);
            b.x = x + bw + 6;
            qpActBar.addChild(b);
        }
        else
        {
            qpActBar.addChild(qpHintStrip("Drag the gold grip to move a quest.",x,W - x,h));
        }
    }
    private static function qpLockUi() : void
    {
        var busy:Boolean = qpJob != null;
        if(qpListBox != null)
        {
            qpListBox.mouseChildren = !busy;
        }
        if(qpTabBar != null)
        {
            qpTabBar.mouseChildren = !busy;
            qpTabBar.alpha = busy ? 0.6 : 1;
        }
        if(qpActBar != null)
        {
            qpActBar.mouseChildren = !busy;
            qpActBar.alpha = busy ? 0.6 : 1;
        }
        if(qpDetBox != null)
        {
            qpDetBox.mouseChildren = !busy;
        }
    }
    private static function qpRefreshList(game:*) : void
    {
        qpBuildList(game,qpShown);
        qpActBarBuild(game);
        qpLockUi();
    }
    private static function qpSelectClick(e:MouseEvent) : void
    {
        try
        {
            if(qpJob != null)
            {
                return;
            }
            qpSelMode = !qpSelMode;
            qpPicked = {};
            qpRefreshList(Main.instance.getGame());
        }
        catch(err:Error)
        {
            qpNote("select",err);
        }
    }
    private static function qpPickedIds(game:*, accepted:Boolean, all:Boolean) : Array
    {
        var w:* = game.world;
        var ids:Array = [];
        var o:*;
        var k:*;
        var s:String;
        for each(o in qpShown)
        {
            s = String(o.QuestID);
            if((all || qpPicked[s] === true) && (o.status != null) == accepted)
            {
                ids.push(s);
            }
        }
        if(all)
        {
            for(k in w.questTree)
            {
                o = w.questTree[k];
                s = String(k);
                if(o != null && (o.status != null) == accepted && ids.indexOf(s) < 0)
                {
                    ids.push(s);
                }
            }
        }
        return ids;
    }
    private static function qpAcceptPicked(e:MouseEvent) : void
    {
        var game:* = Main.instance.getGame();
        try
        {
            qpStartJob(game,"accept",qpPickedIds(game,false,false));
        }
        catch(err:Error)
        {
            qpNote("accept picked",err);
        }
    }
    private static function qpAbandonPicked(e:MouseEvent) : void
    {
        var game:* = Main.instance.getGame();
        try
        {
            qpStartJob(game,"abandon",qpPickedIds(game,true,false));
        }
        catch(err:Error)
        {
            qpNote("abandon picked",err);
        }
    }
    private static function qpTurnInAll(e:MouseEvent) : void
    {
        var game:* = Main.instance.getGame();
        var ids:Array = [];
        var s:String;
        try
        {
            for each(s in qpPickedIds(game,true,true))
            {
                if(game.world.questTree[s].status == "c")
                {
                    ids.push(s);
                }
            }
            qpStartJob(game,"turnin",ids);
        }
        catch(err:Error)
        {
            qpNote("turn in all",err);
        }
    }
    private static function qpAbandonAllClick(e:MouseEvent) : void
    {
        var game:* = Main.instance.getGame();
        var ids:Array;
        var cls:Class = null;
        var m:* = null;
        var ui:DisplayObjectContainer;
        var tl:Point;
        var br:Point;
        var dim:Sprite;
        var r:Rectangle;
        try
        {
            if(qpJob != null)
            {
                return;
            }
            ids = qpPickedIds(game,true,true);
            if(ids.length == 0)
            {
                return;
            }
            qpConfirmClose();
            cls = qpClass("ModalMC") as Class;
            ui = game.ui as DisplayObjectContainer;
            tl = ui.globalToLocal(new Point(0,0));
            br = ui.globalToLocal(new Point(MH_STAGE_W,550));
            qpConfirmLayer = new Sprite();
            qpConfirmLayer.name = "mvsQuestConfirm";
            dim = new Sprite();
            dim.graphics.beginFill(0,0.55);
            dim.graphics.drawRect(tl.x,tl.y,br.x - tl.x,br.y - tl.y);
            dim.graphics.endFill();
            dim.addEventListener(MouseEvent.CLICK,qpConfirmEat,false,0,true);
            dim.addEventListener(MouseEvent.MOUSE_DOWN,qpConfirmEat,false,0,true);
            qpConfirmLayer.addChild(dim);
            ui.addChild(qpConfirmLayer);
            m = new cls();
            qpConfirmLayer.addChild(m);
            m.init({
                "strBody":"Abandon all " + ids.length + (ids.length == 1 ? " quest" : " quests") + " in progress?",
                "callback":qpConfirmed,
                "params":{"ids":ids},
                "btns":"dual"
            });
            m.scaleX = m.scaleY = 1.5;
            r = m.getBounds(qpConfirmLayer);
            m.x += Math.round((tl.x + br.x) / 2 - (r.x + r.width / 2));
            m.y += Math.round((tl.y + br.y) / 2 - (r.y + r.height / 2));
            qpConfirm = m;
            qpConfirmDoneT = 0;
        }
        catch(err:Error)
        {
            qpNote("confirm",err);
            qpConfirm = m;
            qpConfirmClose();
        }
    }
    private static function qpConfirmEat(e:MouseEvent) : void
    {
        e.stopPropagation();
    }
    private static function qpConfirmed(p:Object) : void
    {
        qpConfirmDoneT = getTimer();
        try
        {
            if(p != null && p.accept === true && p.ids is Array && qpRoot != null)
            {
                qpStartJob(Main.instance.getGame(),"abandon",p.ids as Array);
            }
        }
        catch(err:Error)
        {
            qpNote("confirmed",err);
        }
    }
    private static function qpConfirmTick() : void
    {
        if(qpConfirmLayer == null)
        {
            return;
        }
        if(qpConfirm == null || qpConfirm.parent != qpConfirmLayer || qpConfirmDoneT > 0 && getTimer() - qpConfirmDoneT > 3000)
        {
            qpConfirmClose();
        }
    }
    private static function qpConfirmClose() : void
    {
        var m:* = qpConfirm;
        var layer:Sprite = qpConfirmLayer;
        qpConfirm = null;
        qpConfirmLayer = null;
        qpConfirmDoneT = 0;
        if(m != null)
        {
            try
            {
                if(m.parent != null)
                {
                    m.fClose();
                }
            }
            catch(err:Error)
            {
                qpNote("confirm close",err);
                try
                {
                    if(m.parent != null)
                    {
                        m.parent.removeChild(m);
                    }
                }
                catch(e2:Error)
                {
                    qpNote("confirm close remove",e2);
                }
            }
        }
        if(layer != null && layer.parent != null)
        {
            layer.parent.removeChild(layer);
        }
    }
    private static function qpTrackerHide(game:*) : void
    {
        var t:* = null;
        try
        {
            t = game.ui.mcQTracker;
            if(t == null)
            {
                return;
            }
            if(qpTrk == null || qpTrk.mc != t)
            {
                qpTrackerShow();
                qpTrk = {
                    "mc":t,
                    "a":t.alpha,
                    "me":t.mouseEnabled,
                    "mc2":t.mouseChildren
                };
            }
            if(t.alpha != 0)
            {
                t.alpha = 0;
            }
            t.mouseEnabled = false;
            t.mouseChildren = false;
        }
        catch(e:Error)
        {
            qpNote("tracker hide",e);
        }
    }
    private static function qpTrackerShow() : void
    {
        var s:Object = qpTrk;
        qpTrk = null;
        if(s == null)
        {
            return;
        }
        try
        {
            s.mc.alpha = s.a;
            s.mc.mouseEnabled = s.me;
            s.mc.mouseChildren = s.mc2;
        }
        catch(e:Error)
        {
            qpNote("tracker show",e);
        }
    }
    private static function qpStartJob(game:*, kind:String, ids:Array) : void
    {
        if(qpJob != null || ids == null || ids.length == 0)
        {
            return;
        }
        qpJob = {
            "kind":kind,
            "ids":ids.concat(),
            "i":0,
            "done":0,
            "ok":0,
            "late":0,
            "skipped":[],
            "miss":[],
            "phase":"next",
            "t":0,
            "until":0,
            "loadT":0,
            "name":"",
            "sig":"",
            "cancel":false
        };
        qpKeepT = getTimer() + 6000;
        qpSelMode = false;
        qpPicked = {};
        qpJobMsg = "";
        qpSig = "";
        qpPoll(game,true);
    }
    private static function qpCdReady(w:*, name:String) : Boolean
    {
        var lk:* = w.lock != null ? w.lock[name] : null;
        if(lk == null)
        {
            return true;
        }
        return new Date().getTime() - Number(lk.ts) >= Number(lk.cd) + 60;
    }
    private static function qpQuestSig(w:*, q:*) : String
    {
        var s:String = String(q.status);
        var it:*;
        var inv:*;
        for each(it in q.turnin)
        {
            inv = w.invTree[it.ItemID];
            s += "," + (inv != null ? int(inv.iQty) : 0);
        }
        return s;
    }
    private static function qpJobDone(w:*, j:Object, q:*) : Boolean
    {
        if(j.kind == "turnin")
        {
            return q == null || q.status != "c" || qpQuestSig(w,q) != j.sig;
        }
        if(j.kind == "accept")
        {
            return q != null && q.status != null;
        }
        return q == null || q.status == null;
    }
    private static function qpJobSkip(j:Object, list:String) : void
    {
        if(list != "")
        {
            (j[list] as Array).push(j.name);
        }
        j.i++;
        j.done++;
    }
    private static function qpJobStep() : void
    {
        var game:* = null;
        var w:*;
        var j:Object = qpJob;
        var now:int = getTimer();
        var id:String;
        var q:*;
        if(j == null)
        {
            return;
        }
        try
        {
            game = Main.instance.getGame();
            w = game.world;
            if(w == null)
            {
                qpJobEnd(game,"Stopped: the map changed.");
                return;
            }
            qpKeepT = now + 6000;
            if(j.phase == "wait")
            {
                q = w.questTree[j.ids[j.i]];
                if(qpJobDone(w,j,q) || now > j.until)
                {
                    if(!qpJobDone(w,j,q))
                    {
                        j.late++;
                    }
                    j.i++;
                    j.done++;
                    j.phase = "gap";
                    j.t = now + (j.kind == "abandon" ? 250 : 300);
                    qpJobShow();
                }
                return;
            }
            if(j.phase == "gap")
            {
                if(now < j.t)
                {
                    return;
                }
                j.phase = "next";
            }
            if(j.cancel || j.i >= j.ids.length)
            {
                qpJobEnd(game,null);
                return;
            }
            id = String(j.ids[j.i]);
            q = w.questTree[id];
            j.name = q != null && q.sName != null ? String(q.sName) : "Quest " + id;
            if(j.kind == "turnin")
            {
                if(q == null || q.status != "c")
                {
                    qpJobSkip(j,"");
                    return;
                }
                if(q.oRewards != null && q.oRewards.itemsC != null)
                {
                    qpJobSkip(j,"skipped");
                    return;
                }
                if(!qpCdReady(w,"tryQuestComplete"))
                {
                    return;
                }
                if(!w.canTurnInQuest(int(id)))
                {
                    qpJobSkip(j,"miss");
                    return;
                }
                if(!w.coolDown("tryQuestComplete"))
                {
                    return;
                }
                j.sig = qpQuestSig(w,q);
                w.tryQuestComplete(int(id),-1,false,1);
            }
            else if(j.kind == "accept")
            {
                if(q == null)
                {
                    if(j.loadT == 0)
                    {
                        j.loadT = now;
                        qpLoad(w,[id]);
                    }
                    if(now - j.loadT < 4000)
                    {
                        return;
                    }
                    j.loadT = 0;
                    qpJobSkip(j,"miss");
                    return;
                }
                j.loadT = 0;
                if(q.status != null)
                {
                    qpJobSkip(j,"");
                    return;
                }
                if(qpWhy(game,q) != "" || q.hasOwnProperty("sMeta") && q.sMeta != null && String(q.sMeta).indexOf("EmailConfirm") != -1 && int(w.myAvatar.objData.intActivationFlag) < 5)
                {
                    qpJobSkip(j,"miss");
                    return;
                }
                if(!qpCdReady(w,"acceptQuest"))
                {
                    return;
                }
                if(!w.coolDown("acceptQuest"))
                {
                    return;
                }
                w.acceptQuest(int(id));
            }
            else
            {
                if(q == null || q.status == null)
                {
                    qpJobSkip(j,"");
                    return;
                }
                w.abandonQuest(int(id));
            }
            j.ok++;
            j.phase = "wait";
            j.until = now + 4000;
            qpJobShow();
        }
        catch(err:Error)
        {
            qpNote("job",err);
            qpJobEnd(game,"Stopped after an error.");
        }
    }
    private static function qpJobEnd(game:*, why:String) : void
    {
        var j:Object = qpJob;
        var text:String = "";
        var verb:String;
        qpJob = null;
        qpKeepT = getTimer() + 3000;
        if(j != null)
        {
            verb = j.kind == "turnin" ? "Turned in " : (j.kind == "accept" ? "Accepted " : "Abandoned ");
            if(why != null)
            {
                text = why + " ";
            }
            else if(j.cancel)
            {
                text = "Cancelled. ";
            }
            text += verb + j.ok + (j.ok == 1 ? " quest." : " quests.");
            if((j.skipped as Array).length > 0)
            {
                text += " Needs a reward choice: " + (j.skipped as Array).join(", ") + ".";
            }
            if((j.miss as Array).length > 0)
            {
                text += (j.kind == "turnin" ? " Could not turn in: " : " Could not accept: ") + (j.miss as Array).join(", ") + ".";
            }
            qpJobMsg = text;
            qpJobMsgT = getTimer() + 8000;
            if((j.skipped as Array).length > 0 || (j.miss as Array).length > 0)
            {
                try
                {
                    game.addUpdate(text);
                }
                catch(e1:Error)
                {
                    qpNote("job update",e1);
                }
            }
        }
        qpPicked = {};
        qpSig = "";
        try
        {
            if(game != null)
            {
                qpPoll(game,true);
            }
        }
        catch(e2:Error)
        {
            qpNote("job end",e2);
        }
    }
    private static function qpJobPanel() : void
    {
        var W:Number = qpDetW;
        var bw:Number = 104;
        var barW:Number = W - bw - 12;
        var b:Sprite;
        var tf:TextField = qpTf(" ",13,0xE6DCC8,true);
        var bar:Sprite = new Sprite();
        var fill:Shape = new Shape();
        var pct:TextField;
        var g:Graphics = bar.graphics;
        qpBtnRow.addChild(tf);
        g.lineStyle(1.5,QP_TRIM,1,true);
        g.beginFill(0x111111,0.95);
        g.drawRoundRect(0,0,barW,16,8,8);
        g.endFill();
        bar.y = 22;
        bar.addChild(fill);
        pct = qpTf("0%",12,0xFFFFFF,true);
        pct.filters = [new DropShadowFilter(1,45,0,1,2,2,2)];
        bar.addChild(pct);
        qpBtnRow.addChild(bar);
        b = qpJob != null ? qpButton("Cancel","red",bw,36,qpJobCancel) : qpButton("OK","green",bw,36,qpJobOk);
        b.x = W - bw;
        b.y = 2;
        qpBtnRow.addChild(b);
        qpJobUi = {
            "tf":tf,
            "fill":fill,
            "pct":pct,
            "w":barW
        };
        qpJobShow();
    }
    private static function qpJobShow() : void
    {
        var u:Object = qpJobUi;
        var j:Object = qpJob;
        var p:Number = 1;
        var text:String = qpJobMsg;
        var total:int;
        var g:Graphics;
        var m:Matrix;
        var verb:String;
        if(u == null || u.tf.parent == null)
        {
            return;
        }
        try
        {
            if(j != null)
            {
                total = (j.ids as Array).length;
                p = total > 0 ? j.done / total : 1;
                verb = j.kind == "turnin" ? "Turning in " : (j.kind == "accept" ? "Accepting " : "Abandoning ");
                text = verb + Math.min(j.i + 1,total) + " of " + total + ": " + j.name;
                if(j.cancel)
                {
                    text = "Stopping after this one...";
                }
            }
            TextField(u.tf).text = text;
            qpFit(TextField(u.tf),Number(u.w));
            g = Shape(u.fill).graphics;
            g.clear();
            if(p > 0)
            {
                m = new Matrix();
                m.createGradientBox(Number(u.w),16,Math.PI / 2,0,0);
                g.beginGradientFill("linear",[0x4DBA45,0x1B6A18],[1,1],[0,255],m);
                g.drawRoundRect(1,1,Math.max(8,(Number(u.w) - 2) * p),14,7,7);
                g.endFill();
            }
            TextField(u.pct).text = Math.round(p * 100) + "%";
            u.pct.x = Math.round((Number(u.w) - u.pct.width) / 2);
            u.pct.y = Math.round((16 - u.pct.height) / 2);
        }
        catch(err:Error)
        {
            qpNote("job show",err);
        }
    }
    private static function qpJobCancel(e:MouseEvent) : void
    {
        if(qpJob != null)
        {
            qpJob.cancel = true;
            qpJobShow();
        }
    }
    private static function qpJobOk(e:MouseEvent) : void
    {
        qpJobMsg = "";
        qpSig = "";
        try
        {
            qpPoll(Main.instance.getGame(),true);
        }
        catch(err:Error)
        {
            qpNote("job ok",err);
        }
    }
    private static function qpPressTick() : void
    {
        var p:Object = qpPress;
        var row:Sprite;
        if(qpDrag == null || qpDrag.moved || qpJob != null)
        {
            qpPress = null;
            return;
        }
        if(getTimer() - int(p.t) < 450)
        {
            return;
        }
        qpPress = null;
        qpReorderStart(p.row as Sprite);
    }
    private static function qpMovable(d:*) : Boolean
    {
        return qpRowId[d] != null || qpRowGiver[d] != null && qpRowGiver[d] != "pin";
    }
    private static function qpReorderStart(row:Sprite) : void
    {
        var giver:Boolean;
        var h:Number;
        var w0:Number;
        var hl:Shape;
        var gx:*;
        var i:int;
        var d:*;
        var others:Array = [];
        try
        {
            if(row == null || row.parent != qpListBox || qpJob != null)
            {
                return;
            }
            if(qpDropAnim != null)
            {
                qpDropFinish();
                return;
            }
            giver = qpRowGiver[row] != null;
            h = giver ? QP_GIVER_H : QP_ROW_H;
            for(i = 0; i < qpListBox.numChildren; i++)
            {
                d = qpListBox.getChildAt(i);
                if(d != row && qpMovable(d))
                {
                    others.push({
                        "d":d,
                        "j":Math.round((d.y - qpListTop) / h)
                    });
                }
            }
            qpPress = null;
            qpEat = true;
            qpReorder = {
                "row":row,
                "off":qpListBox.mouseY - row.y,
                "kind":(giver ? "g" : "q"),
                "h":h,
                "n":(giver ? qpShownGivers.length : qpShown.length),
                "from":Math.round((row.y - qpListTop) / h),
                "to":Math.round((row.y - qpListTop) / h),
                "others":others
            };
            w0 = row.width;
            qpListBox.setChildIndex(row,qpListBox.numChildren - 1);
            row.scaleX = row.scaleY = 1.04;
            row.x = -Math.round(w0 * 0.02);
            row.filters = [new GlowFilter(QP_GOLD,1,16,16,3,2),new DropShadowFilter(6,90,0,0.6,12,12,1,2)];
            row.alpha = 0.95;
            gx = qpGripX[row];
            if(gx != null)
            {
                hl = new Shape();
                hl.graphics.lineStyle(1.5,0xFFF1B0,1,true);
                hl.graphics.beginFill(QP_GOLD,0.35);
                hl.graphics.drawRoundRect(Number(gx) + 4,h / 2 - 12,26,24,8,8);
                hl.graphics.endFill();
                row.addChild(hl);
            }
            if(qpSlotMark == null)
            {
                qpSlotMark = new Shape();
            }
            qpSlotMark.graphics.clear();
            qpSlotMark.graphics.lineStyle(2,QP_GOLD,0.95,true);
            qpSlotMark.graphics.beginFill(QP_GOLD,0.12);
            qpSlotMark.graphics.drawRoundRect(4,2,qpListW - 14,h - 4,10,10);
            qpSlotMark.graphics.endFill();
            qpSlotMark.y = qpListTop + int(qpReorder.to) * h;
            qpListBox.addChildAt(qpSlotMark,0);
        }
        catch(err:Error)
        {
            qpNote("reorder start",err);
            qpReorder = null;
        }
    }
    private static function qpReorderMove() : void
    {
        var r:Object = qpReorder;
        var vh:Number = Number(qpBoxH[qpListBox].vh);
        var vy:Number = qpListView.mouseY;
        var h:Number = Number(r.h);
        var maxY:Number = qpListTop + Math.max(0,int(r.n) - 1) * h;
        var to:int;
        if(vy < 36)
        {
            qpScrollTo(qpListBox,qpListBox.y + 10);
        }
        else if(vy > vh - 36)
        {
            qpScrollTo(qpListBox,qpListBox.y - 10);
        }
        r.row.y = Math.max(qpListTop,Math.min(maxY,qpListBox.mouseY - Number(r.off)));
        to = Math.max(0,Math.min(int(r.n) - 1,Math.round((r.row.y - qpListTop) / h)));
        if(to != int(r.to))
        {
            r.to = to;
            if(qpSlotMark != null)
            {
                qpSlotMark.y = qpListTop + to * h;
            }
        }
    }
    private static function qpReorderSlide(r:Object) : void
    {
        var o:Object;
        var slot:int;
        var ty:Number;
        var dy:Number;
        var h:Number = Number(r.h);
        var from:int = int(r.from);
        var to:int = int(r.to);
        var top:Number = -qpListBox.y - h;
        var bottom:Number = -qpListBox.y + Number(qpBoxH[qpListBox].vh) + h;
        for each(o in r.others)
        {
            slot = int(o.j);
            if(from < to && slot > from && slot <= to)
            {
                slot--;
            }
            else if(from > to && slot >= to && slot < from)
            {
                slot++;
            }
            ty = qpListTop + slot * h;
            dy = ty - o.d.y;
            if(Math.abs(dy) < 0.6 || o.d.y > bottom && ty > bottom || o.d.y < top && ty < top)
            {
                o.d.y = ty;
            }
            else
            {
                o.d.y += dy * 0.45;
            }
        }
    }
    private static function qpReorderDrop() : void
    {
        var r:Object = qpReorder;
        qpReorder = null;
        if(r == null)
        {
            return;
        }
        qpEat = true;
        qpDropAnim = {
            "r":r,
            "ty":qpListTop + int(r.to) * Number(r.h),
            "t":getTimer()
        };
    }
    private static function qpDropTick() : void
    {
        var a:Object = qpDropAnim;
        var r:Object = a.r;
        var row:Sprite = r.row as Sprite;
        var k:Number;
        row.y += (Number(a.ty) - row.y) * 0.5;
        k = row.scaleX + (1 - row.scaleX) * 0.5;
        row.scaleX = row.scaleY = k;
        row.x *= 0.5;
        qpReorderSlide(r);
        if(getTimer() - int(a.t) >= 130)
        {
            qpDropFinish();
        }
    }
    private static function qpDropFinish() : void
    {
        var a:Object = qpDropAnim;
        var r:Object;
        var game:*;
        var id:String;
        var from:int = -1;
        var to:int;
        var i:int;
        var o:*;
        var d:*;
        var fl:Shape;
        qpDropAnim = null;
        if(qpSlotMark != null && qpSlotMark.parent != null)
        {
            qpSlotMark.parent.removeChild(qpSlotMark);
        }
        if(a == null)
        {
            return;
        }
        r = a.r;
        to = int(r.to);
        try
        {
            game = Main.instance.getGame();
            if(r.kind == "g")
            {
                id = String(qpRowGiver[r.row]);
                for(i = 0; i < qpShownGivers.length; i++)
                {
                    if(String(qpShownGivers[i].k) == id)
                    {
                        from = i;
                        break;
                    }
                }
                to = Math.max(0,Math.min(qpShownGivers.length - 1,to));
                if(from >= 0 && to != from)
                {
                    o = qpShownGivers.splice(from,1)[0];
                    qpShownGivers.splice(to,0,o);
                    qpSaveGiverOrder(game);
                }
            }
            else
            {
                id = String(qpRowId[r.row]);
                for(i = 0; i < qpShown.length; i++)
                {
                    if(String(qpShown[i].QuestID) == id)
                    {
                        from = i;
                        break;
                    }
                }
                to = Math.max(0,Math.min(qpShown.length - 1,to));
                if(from >= 0 && to != from)
                {
                    o = qpShown.splice(from,1)[0];
                    qpShown.splice(to,0,o);
                    qpSaveOrder(game,qpTab == "p" ? "p" : "l");
                }
            }
            qpEat = true;
            qpBuildList(game,qpShown);
            for(i = 0; i < qpListBox.numChildren; i++)
            {
                d = qpListBox.getChildAt(i);
                if(r.kind == "g" ? String(qpRowGiver[d]) == id : String(qpRowId[d]) == id)
                {
                    fl = new Shape();
                    fl.graphics.beginFill(QP_GOLD,1);
                    fl.graphics.drawRoundRect(4,2,qpListW - 14,Number(r.h) - 4,10,10);
                    fl.graphics.endFill();
                    fl.alpha = 0.55;
                    Sprite(d).addChild(fl);
                    qpFlash = {
                        "s":fl,
                        "t":getTimer()
                    };
                    break;
                }
            }
        }
        catch(err:Error)
        {
            qpNote("reorder",err);
        }
    }
    private static function qpFlashTick() : void
    {
        var f:Object = qpFlash;
        var p:Number = (getTimer() - int(f.t)) / 320;
        if(p >= 1 || f.s.parent == null)
        {
            if(f.s.parent != null)
            {
                f.s.parent.removeChild(f.s);
            }
            qpFlash = null;
            return;
        }
        f.s.alpha = 0.55 * (1 - p);
    }
    private static function qpDetGiver(q:*) : Sprite
    {
        var id:String = String(q.QuestID);
        var key:* = qpQGiver[id];
        var g:Object = key != null ? qpGiverEntry(String(key)) : null;
        var name:String = "";
        var bd:BitmapData = null;
        var p:Object;
        var box:Sprite;
        var slot:Sprite;
        var pic:Bitmap;
        var tf:TextField;
        if(g != null)
        {
            name = String(g.n);
            bd = g.bd as BitmapData;
        }
        else
        {
            p = qpPinFind(id);
            if(p != null && p.g != null)
            {
                name = String(p.g);
            }
        }
        if(name == "" && bd == null)
        {
            return null;
        }
        box = new Sprite();
        box.mouseEnabled = false;
        box.mouseChildren = false;
        slot = qpSlot(QP_GOLD,74);
        slot.x = 23;
        box.addChild(slot);
        if(bd != null)
        {
            pic = new Bitmap(bd,"auto",true);
            pic.width = 70;
            pic.height = 70;
            pic.x = slot.x + 2;
            pic.y = 2;
            box.addChild(pic);
        }
        else
        {
            tf = qpTf("!",40,QP_GOLD,true);
            tf.x = Math.round(slot.x + (74 - tf.width) / 2);
            tf.y = Math.round((74 - tf.height) / 2);
            box.addChild(tf);
        }
        if(name != "")
        {
            tf = qpTf(name,15,QP_GOLD,true);
            qpFit(tf,120);
            tf.x = Math.round((120 - tf.width) / 2);
            tf.y = 76;
            tf.filters = [new DropShadowFilter(1,45,0,1,2,2,2)];
            box.addChild(tf);
        }
        return box;
    }
    private static function qpPinClick(e:MouseEvent) : void
    {
        var game:* = Main.instance.getGame();
        var q:*;
        var prefs:Object;
        var pins:Array;
        var id:String;
        var i:int;
        var key:*;
        var g:Object;
        var gn:String = "";
        try
        {
            q = qpSel != "" ? game.world.questTree[qpSel] : null;
            if(q == null)
            {
                return;
            }
            id = String(q.QuestID);
            prefs = qpPrefsLoad(game);
            pins = prefs.pins as Array;
            for(i = 0; i < pins.length; i++)
            {
                if(String(pins[i].id) == id)
                {
                    pins.splice(i,1);
                    qpPrefsSave(game);
                    qpSig = "";
                    qpPoll(game,true);
                    return;
                }
            }
            key = qpQGiver[id];
            g = key != null ? qpGiverEntry(String(key)) : null;
            if(g != null)
            {
                gn = String(g.n);
            }
            pins.push({
                "id":id,
                "n":String(q.sName),
                "g":gn
            });
            if(pins.length > 50)
            {
                pins.shift();
            }
            qpPrefsSave(game);
            qpSig = "";
            qpPoll(game,true);
        }
        catch(err:Error)
        {
            qpNote("pin",err);
        }
    }
    private static function qpCloseClick(e:MouseEvent) : void
    {
        var game:* = Main.instance.getGame();
        var prev:*;
        var f:* = qpFrameMc;
        try
        {
            prev = game.ui.getChildByName("qRewardPrev");
            if(prev != null)
            {
                prev.fClose();
            }
        }
        catch(e1:Error)
        {
            qpNote("close preview",e1);
        }
        qpClose();
        try
        {
            if(f != null && f.parent != null)
            {
                f.fClose();
            }
        }
        catch(e2:Error)
        {
            qpNote("close frame",e2);
            try
            {
                if(f.parent != null)
                {
                    f.parent.removeChild(f);
                }
            }
            catch(e3:Error)
            {
                qpNote("close frame remove",e3);
            }
        }
    }
    private static function qpClose() : void
    {
        qpInfoClose();
        qpConfirmClose();
        qpTrackerShow();
        qpJob = null;
        qpJobUi = null;
        qpDragEnd();
        qpClearCards();
        qpKillStep();
        try
        {
            if(qpBg != null)
            {
                qpBg.btnClose.removeEventListener(MouseEvent.CLICK,qpCloseClick);
            }
        }
        catch(e1:Error)
        {
            qpNote("close button",e1);
        }
        if(qpListView != null)
        {
            qpListView.removeEventListener(MouseEvent.MOUSE_DOWN,qpDown);
            qpListView.removeEventListener(MouseEvent.MOUSE_WHEEL,qpWheel);
        }
        if(qpDetView != null)
        {
            qpDetView.removeEventListener(MouseEvent.MOUSE_DOWN,qpDown);
            qpDetView.removeEventListener(MouseEvent.MOUSE_WHEEL,qpWheel);
        }
        if(qpRoot != null)
        {
            qpRoot.removeEventListener(Event.ENTER_FRAME,qpTick);
            if(qpRoot.parent != null)
            {
                qpRoot.parent.removeChild(qpRoot);
            }
        }
        qpRoot = null;
        qpReorder = null;
        qpDropAnim = null;
        qpFlash = null;
        qpSlotMark = null;
        qpTabBar = null;
        qpActBar = null;
        qpPlaque = null;
        qpRowGiver = new Dictionary(true);
        qpBg = null;
        qpTitleTf = null;
        qpListView = null;
        qpListBox = null;
        qpListBar = null;
        qpDetView = null;
        qpDetBox = null;
        qpDetBar = null;
        qpBtnRow = null;
        qpFrameMc = null;
        qpIds = [];
        qpSel = "";
        qpDetFor = "";
        qpSig = "";
        qpCan = false;
        qpMax = 0;
        qpWait = 0;
        qpChoice = -1;
        qpCardsTick = true;
        qpRowId = new Dictionary(true);
        qpRowItem = new Dictionary(true);
        qpBoxH = new Dictionary(true);
    }
    private static function qpEsc(s:String) : String
    {
        return s.split("\\").join("\\\\").split("\"").join("\\\"").split("\n").join("\\n").split("\r").join("\\r").split("\t").join("\\t");
    }
    public static function questState() : String
    {
        var game:*;
        var q:* = null;
        var n:int = 0;
        var s:String;
        var open:Boolean = qpRoot != null && qpRoot.stage != null;
        var option:Boolean = false;
        try
        {
            game = Main.instance.getGame();
            if(game != null)
            {
                option = mhOn && mvsOpt(game,"mvsQuestUi");
                for each(s in qpIds)
                {
                    if(game.world.questTree[s] != null)
                    {
                        n++;
                    }
                }
                if(qpSel != "")
                {
                    q = game.world.questTree[qpSel];
                }
            }
        }
        catch(e:Error)
        {
            qpNote("state",e);
        }
        return "{\"open\":" + open + ",\"option\":" + option + ",\"mode\":\"" + qpMode + "\",\"count\":" + n + ",\"selected\":" + (qpSel == "" ? "null" : String(int(qpSel))) + ",\"status\":" + (q == null || q.status == null ? "null" : "\"" + qpEsc(String(q.status)) + "\"") + ",\"canTurnIn\":" + qpCan + ",\"max\":" + qpMax + ",\"choice\":" + qpChoice + ",\"pending\":" + (qpWait > 0) + ",\"stepper\":" + (qpStep != null ? "\"game\"" : (qpStepBox != null ? "\"own\"" : "null")) + ",\"giver\":" + (qpGiverName != "" ? "\"" + qpEsc(qpGiverName) + "\"" : "null") + ",\"drops\":{\"asked\":" + qpDropAsked + ",\"got\":" + qpDropGot + ",\"monsters\":" + qpCount(qpDrops) + ",\"queued\":" + qpDropQueue.length + "},\"shops\":" + qpCount(qpShops) + ",\"origins\":" + qpCount(qpOrigins) + ",\"originNames\":" + qpCount(qpOriginNames) + ",\"repeats\":" + qpNoteRepeat + ",\"tab\":\"" + (qpTab == "p" ? "inProgress" : "loaded") + "\",\"level\":\"" + qpEsc(qpLevel) + "\",\"givers\":" + qpGivers.length + ",\"selectMode\":" + qpSelMode + ",\"picked\":" + qpCount(qpPicked) + ",\"pinned\":" + qpPinList().length + ",\"shown\":" + qpShown.length + ",\"job\":" + (qpJob == null ? "null" : "{\"kind\":\"" + qpJob.kind + "\",\"done\":" + qpJob.done + ",\"total\":" + qpJob.ids.length + ",\"pct\":" + Math.round(qpJob.ids.length > 0 ? qpJob.done * 100 / qpJob.ids.length : 100) + ",\"ok\":" + qpJob.ok + ",\"skipped\":" + (qpJob.skipped.length + qpJob.miss.length) + ",\"cancel\":" + qpJob.cancel + "}") + ",\"jobMsg\":\"" + qpEsc(qpJobMsg) + "\",\"drag\":" + (qpReorder != null) + ",\"orders\":" + qpOrderCounts() + ",\"dropAnim\":" + (qpDropAnim != null) + ",\"memberIcon\":" + (qpMemberBd != null ? "\"native\"" : (qpMemberTried ? "\"drawn\"" : "null")) + ",\"errors\":" + mvsErrCount + ",\"lastError\":\"" + qpEsc(qpErr) + "\"}";
    }
    private static function qpOrderCounts() : String
    {
        var o:Object = qpPrefs != null && qpPrefs.order != null ? qpPrefs.order : {};
        return "{\"p\":" + (o.p is Array ? o.p.length : 0) + ",\"l\":" + (o.l is Array ? o.l.length : 0) + ",\"g\":" + (o.g is Array ? o.g.length : 0) + "}";
    }
    private static function qpCount(o:Object) : int
    {
        var n:int = 0;
        var k:String;
        for(k in o)
        {
            n++;
        }
        return n;
    }
    public static function guildOpen() : String
    {
        try
        {
            var game:* = Main.instance.getGame();
            if(game == null || game.world == null)
            {
                return "null";
            }
            game.world.showGuildList();
            return "ok";
        }
        catch(e:Error)
        {
            mvsNote("guildOpen",e);
        }
        return "error";
    }
    private static function chatReady(game:*) : Boolean
    {
        try
        {
            return game.ui != null && game.ui.mcInterface != null && game.chatF != null;
        }
        catch(e:Error)
        {
            return false;
        }
        return false;
    }
    private static function chatFrame(game:*) : void
    {
        var want:Boolean = mhOn && mvsOpt(game,"mvsChatUi");
        if(!want)
        {
            if(chatActive)
            {
                chatOff(game);
            }
            return;
        }
        if(!chatReady(game))
        {
            return;
        }
        chatActive = true;
        if(mhChatMode(game) == 1)
        {
            chatNcLines(game,true);
        }
        else
        {
            chatClassicSize(game,true);
        }
        if(mhStreamOn)
        {
            return;
        }
        if(chatTyping(game))
        {
            chatOpen = true;
            chatSawFocus = true;
        }
        else if(chatOpen && (chatSawFocus || mvsNativeTick - chatOpenTick > CHAT_FOCUS_WAIT))
        {
            chatOpen = false;
            chatSawFocus = false;
        }
        chatBar(game,chatOpen);
    }
    private static function chatTyping(game:*) : Boolean
    {
        try
        {
            var f:* = game.stage != null ? game.stage.focus : null;
            if(f == null)
            {
                return false;
            }
            var mci:* = game.ui.mcInterface;
            return f == mci.te || f == mci.ncText;
        }
        catch(e:Error)
        {
            mvsNote("chatFocus",e);
        }
        return false;
    }
    private static function chatBar(game:*, show:Boolean) : void
    {
        var o:*;
        if(show)
        {
            for each(o in chatHid)
            {
                if(o != null)
                {
                    o.visible = true;
                }
            }
            chatHid = [];
            return;
        }
        var mci:* = null;
        try
        {
            mci = game.ui.mcInterface;
        }
        catch(e:Error)
        {
            mvsNote("chatBar",e);
            return;
        }
        if(mci == null)
        {
            return;
        }
        var names:Array = mhChatMode(game) == 1 ? CHAT_BAR_NC : CHAT_BAR_CLASSIC;
        for each(var n:String in names)
        {
            o = null;
            try
            {
                o = mci[n];
            }
            catch(e2:Error)
            {
                o = null;
            }
            if(o is DisplayObject && o.visible)
            {
                o.visible = false;
                if(chatHid.indexOf(o) < 0)
                {
                    chatHid.push(o);
                }
            }
        }
    }
    private static function chatEntryText(game:*) : String
    {
        try
        {
            var mci:* = game.ui.mcInterface;
            return String(mhChatMode(game) == 1 ? mci.ncText.text : mci.te.text);
        }
        catch(e:Error)
        {
            mvsNote("chatText",e);
        }
        return "";
    }
    private static function chatCloseEntry(game:*) : void
    {
        try
        {
            game.key_ChatEntry(new KeyboardEvent(KeyboardEvent.KEY_DOWN,true,false,0,27));
        }
        catch(e:Error)
        {
            mvsNote("chatClose",e);
            if(game.stage != null)
            {
                game.stage.focus = null;
            }
        }
    }
            private static function chatOpenEntry(game:*) : void
    {
        var opened:Boolean = false;
        try
        {
            game.chatF.openMsgEntry();
            opened = true;
        }
        catch(e:Error)
        {
            opened = false;
        }
        if(opened)
        {
            return;
        }
        try
        {
            game.key_StageGame(new KeyboardEvent(KeyboardEvent.KEY_DOWN,true,false,13,13));
        }
        catch(e2:Error)
        {
            mvsNote("chatEnter",e2);
        }
    }
    public static function chatToggle() : String
    {
        var game:*;
        try
        {
            game = Main.instance.getGame();
            if(game == null || !chatReady(game))
            {
                return "closed";
            }
            if(!(mhOn && mvsOpt(game,"mvsChatUi")))
            {
                chatOpenEntry(game);
                return "open";
            }
            if(mhStreamOn)
            {
                return chatOpen ? "open" : "closed";
            }
            if(chatOpen && chatEntryText(game).length == 0)
            {
                chatOpen = false;
                chatSawFocus = false;
                chatCloseEntry(game);
                chatBar(game,false);
            }
            else if(chatOpen)
            {
                var entry:* = mhChatMode(game) == 1 ? game.ui.mcInterface.ncText : game.ui.mcInterface.te;
                if(game.stage != null && entry != null)
                {
                    game.stage.focus = entry;
                }
            }
            else
            {
                chatOpen = true;
                chatSawFocus = false;
                chatOpenTick = mvsNativeTick;
                chatBar(game,true);
                chatOpenEntry(game);
            }
        }
        catch(e:Error)
        {
            mvsNote("chatToggle",e);
        }
        return chatOpen ? "open" : "closed";
    }
    public static function chatState() : String
    {
        try
        {
            var game:* = Main.instance.getGame();
            if(game != null && !(mhOn && mvsOpt(game,"mvsChatUi")))
            {
                return "open";
            }
        }
        catch(e:Error)
        {
            mvsNote("chatState",e);
        }
        return chatOpen ? "open" : "closed";
    }
    private static function chatOff(game:*) : void
    {
        chatActive = false;
        chatBar(game,true);
        chatOpen = false;
        chatSawFocus = false;
        chatNcLines(game,false);
        chatClassicSize(game,false);
    }
    private static function chatClassicSize(game:*, on:Boolean) : void
    {
        var ti:TextField = null;
        try
        {
            ti = game.ui.mcInterface.textLine.ti as TextField;
        }
        catch(e:Error)
        {
            ti = null;
        }
        var f:TextFormat;
        if(on)
        {
            if(ti == null || chatTpl == ti)
            {
                return;
            }
            chatTpl = ti;
            f = ti.defaultTextFormat;
            chatTplSize = Number(f.size) > 0 ? Number(f.size) : 11;
            f.size = Math.round(chatTplSize * CHAT_K);
            ti.defaultTextFormat = f;
            chatReflow(game);
            return;
        }
        if(chatTpl == null)
        {
            return;
        }
        if(chatTpl == ti)
        {
            f = ti.defaultTextFormat;
            f.size = chatTplSize;
            ti.defaultTextFormat = f;
            chatReflow(game);
        }
        chatTpl = null;
    }
    private static function chatReflow(game:*) : void
    {
        var cf:* = null;
        var data:* = null;
        var opts:* = null;
        try
        {
            cf = game.chatF;
            data = game.litePreference.data;
            opts = data.dOptions;
        }
        catch(e0:Error)
        {
            mvsNote("chatReflow0",e0);
            return;
        }
        if(cf == null || data == null || opts == null)
        {
            return;
        }
        var hadF:Boolean = "bChatFilter" in data;
        var oldF:* = data.bChatFilter;
        var hadT:Boolean = "timeStamps" in opts;
        var oldT:* = opts["timeStamps"];
        try
        {
            if(Boolean(oldF && oldT))
            {
                opts["timeStamps"] = false;
            }
            else
            {
                data.bChatFilter = true;
                opts["timeStamps"] = true;
            }
            cf.writeText(cf.panelIndex);
        }
        catch(e1:Error)
        {
            mvsNote("chatReflow1",e1);
        }
        if(hadF)
        {
            data.bChatFilter = oldF;
        }
        else
        {
            delete data.bChatFilter;
        }
        if(hadT)
        {
            opts["timeStamps"] = oldT;
        }
        else
        {
            delete opts["timeStamps"];
        }
        try
        {
            cf.writeText(cf.panelIndex);
        }
        catch(e2:Error)
        {
            mvsNote("chatReflow2",e2);
        }
    }
    private static function chatNcLines(game:*, on:Boolean) : void
    {
        var box:DisplayObjectContainer = null;
        try
        {
            box = game.ui.nc.ncTextLine as DisplayObjectContainer;
        }
        catch(e:Error)
        {
            box = null;
        }
        if(box == null || box.numChildren == 0)
        {
            return;
        }
        if(on && chatNcDone[box.getChildAt(box.numChildren - 1)] !== undefined || !on && chatNcCount <= 0)
        {
            return;
        }
        var oldH:Number = box.height;
        var lastH:Number = box.getChildAt(box.numChildren - 1).height;
        var changed:Boolean = false;
        var i:int = 0;
        var mc:DisplayObjectContainer;
        var mo:*;
        while(i < box.numChildren)
        {
            mc = box.getChildAt(i) as DisplayObjectContainer;
            if(mc != null && mc.numChildren > 0)
            {
                var tf:TextField = mc.getChildAt(0) as TextField;
                mo = mc;
                var ts:Boolean = mo.isTS == true;
                var saved:* = chatNcDone[mc];
                if(tf != null && on && saved === undefined)
                {
                    chatNcDone[mc] = {
                        "x":mc.x,
                        "w":tf.width
                    };
                    chatNcCount++;
                    if(!ts)
                    {
                        var nx:Number = mc.x * CHAT_K;
                        tf.width = Math.max(40,(mc.x + tf.width - nx) / CHAT_K);
                        mc.x = nx;
                    }
                    mc.scaleX = mc.scaleY = CHAT_K;
                    changed = true;
                }
                else if(tf != null && !on && saved !== undefined)
                {
                    tf.width = saved.w;
                    mc.x = saved.x;
                    mc.scaleX = mc.scaleY = 1;
                    delete chatNcDone[mc];
                    chatNcCount--;
                    changed = true;
                }
            }
            i++;
        }
        if(!changed)
        {
            return;
        }
        var y:Number = box.getChildAt(0).y;
        var first:Boolean = true;
        i = 0;
        while(i < box.numChildren)
        {
            var c:DisplayObject = box.getChildAt(i);
            mo = c;
            if(mo.isTS == true)
            {
                c.y = first ? y : y + 1.55;
            }
            else
            {
                c.y = y;
                y += c.height;
                first = false;
            }
            i++;
        }
        box.y -= box.height - oldH + (box.getChildAt(box.numChildren - 1).height - lastH);
    }
    private static function mhFrame(game:*):void {
        if (mhPresetPending != null) {
            try {
                mhPresetApply(game);
            } catch (ep:Error) {
                mvsNote("preset", ep);
                mhPresetPending = null;
            }
        }
        try {
            mhStreamer(game);
        } catch (es:Error) {
        }
        if (mhOn) {
            try {
                mhOptSync(game);
                mhOptions(game);
            } catch (eo:Error) {
            }
            try {
                if (mhMobile(game)) {
                    mhJoystick(game, mvsOpt(game, "mvsJoystick"));
                }
            } catch (ej:Error) {
            }
        }
        try {
            mvsNativeFrame(game);
        } catch (en:Error) {
            mvsNote("native", en);
        }
        if (!(mhOn && mhMobile(game) && mhLayoutOn(game))) {
            if (mhApplied) {
                mhRestore(game);
            }
            return;
        }
        mhApplied = true;
        try {
            mhLayoutBar(game);
        } catch (e1:Error) {
        }
        try {
            mhPlaceTray(game);
        } catch (e2:Error) {
        }
        try {
            mhLayoutSkills(game);
        } catch (e3:Error) {
        }
        try {
            if (mvsOpt(game, "mvsPortraits")) {
                mhPortraits(game);
            } else {
                mhUndoPortraits();
            }
        } catch (e4:Error) {
            mvsNote("portraits", e4);
        }
        try {
            mhLayoutHud(game);
        } catch (e5:Error) {
            mvsNote("hud", e5);
        }
    }
    public static function mhMobileActive():Boolean {
        try {
            return mhMobile(skua.Main.instance.getGame());
        } catch (e:Error) {
        }
        return false;
    }
    private static function mhMobile(game:*):Boolean {
        try {
            if (mhMobileClass == null) {
                mhMobileClass = game.loaderInfo.applicationDomain.getDefinition("liteAssets.mobile.Mobile");
            }
            return Boolean(mhMobileClass.active) && game.ui != null && game.ui.mcInterface != null;
        } catch (e:Error) {
        }
        return false;
    }
    private static function mhLayoutBar(game:*):void {
        var mci:DisplayObjectContainer = game.ui.mcInterface as DisplayObjectContainer;
        var bar:DisplayObjectContainer = game.ui.mcInterface.actBar as DisplayObjectContainer;
        if (bar == null) {
            return;
        }
        if (bar !== mhBar) {
            mhUndoBar();
            var b0:DisplayObject = bar.getChildByName("blank0");
            var b1:DisplayObject = bar.getChildByName("blank1");
            var b5:DisplayObject = bar.getChildByName("blank5");
            if (b0 == null || b5 == null) {
                return;
            }
            mhBar = bar;
            mhBarVis = bar.visible;
            mhBarX = bar.x;
            mhBarY = bar.y;
            mhSlot = b5.getBounds(bar);
            mhPitch = b1 != null && b1.x - b0.x > 20 ? b1.x - b0.x : 45;
            mhSeen = new Dictionary(true);
            mhSeen[b5] = true;
            mhHideLabels(mci);
        }
        bar.x = mhBarX + mhPitch + MH_POT_GAP;
        bar.y = mhBarY;
        var barVis:Boolean = mvsOpt(game, "mvsPotionSlot") ? false : mhBarVis;
        if (bar.visible != barVis) {
            bar.visible = barVis;
        }
        var cx:Number = mhSlot.x + mhSlot.width / 2;
        var cy:Number = mhSlot.y + mhSlot.height / 2;
        var pot:DisplayObject = bar.getChildByName("i6");
        var i:int = 0;
        while (i < bar.numChildren) {
            var c:DisplayObject = bar.getChildAt(i);
            i++;
            if (mhSeen[c]) {
                continue;
            }
            var r:Rectangle = c.getBounds(bar);
            if (r.width <= 0) {
                continue;
            }
            mhSeen[c] = true;
            var mx:Number = r.x + r.width / 2;
            if (mx < mhSlot.left - 6 || mx > mhSlot.right + 6) {
                continue;
            }
            if (pot != null && c !== pot && mhSameMatrix(c.transform.matrix, pot.transform.matrix)) {
                continue;
            }
            c.scaleX *= MH_POT_SCALE;
            c.scaleY *= MH_POT_SCALE;
            c.x = cx + (c.x - cx) * MH_POT_SCALE;
            c.y = cy + (c.y - cy) * MH_POT_SCALE;
            mhScaled.push(c);
        }
        if (mhMask == null) {
            mhMask = new Shape();
        }
        if (mhMask.parent !== mci) {
            mci.addChild(mhMask);
        }
        var hw:Number = mhSlot.width * MH_POT_SCALE / 2 + 1;
        var hh:Number = mhSlot.height * MH_POT_SCALE / 2 + 10;
        var g:Graphics = mhMask.graphics;
        g.clear();
        g.beginFill(0);
        g.drawRect(bar.x + cx - hw, bar.y + cy - hh, hw * 2, hh * 2);
        g.endFill();
        if (bar.mask !== mhMask) {
            bar.mask = mhMask;
        }
        var s:int = 1;
        while (s <= 5) {
            var icon:InteractiveObject = bar.getChildByName("i" + s) as InteractiveObject;
            if (icon != null) {
                icon.mouseEnabled = false;
            }
            s++;
        }
        mhMenu = game.ui.mcInterface.mcMenu;
        if (mhMenu != null) {
            mhMenu.visible = false;
        }
        var area:DisplayObject = game.ui.mcInterface.areaList as DisplayObject;
        if (area != null) {
            if (area !== mhArea) {
                mhArea = area;
                mhAreaY = area.y;
            }
            area.y = Math.round(mhBarY + cy + 5);
        }
    }
    private static function mhSameMatrix(a:Matrix, b:Matrix):Boolean {
        return Math.abs(a.a - b.a) < 0.001 && Math.abs(a.d - b.d) < 0.001 && Math.abs(a.tx - b.tx) < 0.5 && Math.abs(a.ty - b.ty) < 0.5;
    }
    private static function mhHideLabels(mci:DisplayObjectContainer):void {
        var left:Number = mhBarX - 4;
        var right:Number = mhBarX + mhSlot.right + 4;
        var i:int = 0;
        while (i < mci.numChildren) {
            var c:DisplayObject = mci.getChildAt(i);
            i++;
            if (c === mhBar || c === mhMask || !c.visible) {
                continue;
            }
            var r:Rectangle = c.getBounds(mci);
            if (r.width > 0 && r.left >= left && r.right <= right && r.top >= mhBarY - 8 && r.bottom <= mhBarY + 52) {
                c.visible = false;
                mhHidden.push(c);
            }
        }
    }
    private static function mhUndoBar():void {
        if (mhBar != null) {
            mhBar.x = mhBarX;
            mhBar.y = mhBarY;
            mhBar.visible = mhBarVis;
            if (mhBar.mask === mhMask) {
                mhBar.mask = null;
            }
            var s:int = 1;
            while (s <= 5) {
                var icon:InteractiveObject = mhBar.getChildByName("i" + s) as InteractiveObject;
                if (icon != null) {
                    icon.mouseEnabled = true;
                }
                s++;
            }
            if (mhSlot != null) {
                var cx:Number = mhSlot.x + mhSlot.width / 2;
                var cy:Number = mhSlot.y + mhSlot.height / 2;
                for each (var c:DisplayObject in mhScaled) {
                    if (c.parent === mhBar) {
                        c.scaleX /= MH_POT_SCALE;
                        c.scaleY /= MH_POT_SCALE;
                        c.x = cx + (c.x - cx) / MH_POT_SCALE;
                        c.y = cy + (c.y - cy) / MH_POT_SCALE;
                    }
                }
            }
        }
        mhScaled = [];
        for each (var h:DisplayObject in mhHidden) {
            h.visible = true;
        }
        mhHidden = [];
        if (mhMask != null && mhMask.parent != null) {
            mhMask.parent.removeChild(mhMask);
        }
        mhBar = null;
    }
    private static function mhPlaceTray(game:*):void {
        var ui:DisplayObjectContainer = game.ui as DisplayObjectContainer;
        if (mhTray == null || mhTray.parent !== ui) {
            mhTray = null;
            var i:int = 0;
            while (i < ui.numChildren) {
                var c:DisplayObject = ui.getChildAt(i);
                if (getQualifiedClassName(c) == "liteAssets.mobile::DropTray") {
                    mhTray = c;
                    break;
                }
                i++;
            }
        }
        if (mhTray == null || mhBar == null) {
            return;
        }
        var pos:* = null;
        try {
            pos = game.litePreference.data.dOptions.posDrops;
        } catch (e:Error) {
        }
        if (pos != null || mhTray.numChildren == 0) {
            mhTray.x = mhTray.y = 0;
            return;
        }
        var row:DisplayObjectContainer = mhTray.getChildAt(0) as DisplayObjectContainer;
        var plate:DisplayObject = row.numChildren > 0 ? row.getChildAt(0) : row;
        var b0:Rectangle = mhBar.getChildByName("blank0").getBounds(ui);
        var tx:Number = b0.x - mhPitch - MH_POT_GAP - 5;
        var ty:Number = b0.y - 5;
        var gold:DisplayObject = game.ui.mcInterface.mcGold as DisplayObject;
        if (gold != null && gold.visible) {
            ty = Math.min(ty, gold.getBounds(ui).top + 1 - plate.height);
        }
        mhTray.x = Math.round(tx - row.x);
        mhTray.y = Math.round(ty - row.y);
        for (var k:int = 0; k < mhTray.numChildren; k++) {
            var card:DisplayObject = mhTray.getChildAt(k);
            if (getQualifiedClassName(card) != "liteAssets.mobile::DropPopover") {
                continue;
            }
            var gx:Number = card.x + mhTray.x;
            var gy:Number = card.y + mhTray.y;
            var fx:Number = Math.max(6, Math.min(MH_STAGE_W - 6 - card.width, gx));
            var fy:Number = Math.max(6, gy);
            if (fx != gx) {
                card.x = Math.round(fx - mhTray.x);
            }
            if (fy != gy) {
                card.y = Math.round(fy - mhTray.y);
            }
        }
    }
    private static function mhLayoutSkills(game:*):void {
        if (mhCluster == null || mhCluster.stage == null) {
            mhCluster = null;
            mhClusterPos = null;
            if (mhClusterAt-- > 0) {
                return;
            }
            mhClusterAt = 30;
            mhCluster = mhFind(game.ui as DisplayObjectContainer, "liteAssets.mobile::SkillCluster", 0);
            if (mhCluster == null) {
                return;
            }
        }
        var ring:DisplayObjectContainer = mhCluster.numChildren > 1 ? mhCluster.getChildAt(1) as DisplayObjectContainer : null;
        if (ring == null || ring.numChildren < 7) {
            return;
        }
        var i:int;
        if (mhClusterPos == null) {
            mhClusterPos = [];
            i = 0;
            while (i < 7) {
                var d:DisplayObject = ring.getChildAt(i);
                mhClusterPos.push([d.x, d.y, d.scaleX, d.scaleY]);
                i++;
            }
        }
        var x0:Number = mhClusterPos[0][0];
        var y0:Number = mhClusterPos[0][1];
        var rA:Number = mhHalf(ring.getChildAt(0));
        var rS:Number = mhHalf(ring.getChildAt(1));
        var rD:Number = mhHalf(ring.getChildAt(6)) - 4;
        if (!(rA > 10 && rS > 10)) {
            return;
        }
        i = 1;
        while (i <= 4) {
            var d2:Number = i == 4 ? rA * 2 + MH_GAP : rA + rS + MH_GAP;
            mhPlace(ring.getChildAt(i), x0, y0, MH_ANGLE[i], d2);
            i++;
        }
        var s5:DisplayObject = ring.getChildAt(4);
        s5.scaleX = s5.scaleY = rA / rS;
        mhPlacePotion(game, ring, x0, y0, rA, rS, rD);
        mhLowerSkills(game, ring);
    }
    private static function mhLowerSkills(game:*, ring:DisplayObjectContainer):void {
        if (mhBar == null || mhSlot == null) {
            return;
        }
        var ui:DisplayObjectContainer = game.ui as DisplayObjectContainer;
        var handle:DisplayObject = mhHandle(ring);
        ring.y = 0;
        if (handle != null) {
            handle.y = 0;
        }
        if (!mvsOpt(game, "mvsSkillLift")) {
            return;
        }
        var bottom:Number = -10000;
        for each (var i:int in (mvsOpt(game, "mvsPotionSlot") ? [0, 1, 2, 3, 4, 5, 6] : [0, 1, 2, 3, 4, 6])) {
            bottom = Math.max(bottom, ring.getChildAt(i).getBounds(ui).bottom);
        }
        var want:Number = game.ui.mcInterface.y + mhBarY + mhSlot.y - MH_SKILL_LIFT;
        var dy:Number = bottom > -10000 ? Math.max(-40, Math.round(want - bottom)) : 0;
        ring.y = dy;
        if (handle != null) {
            handle.y = dy;
        }
    }
    private static function mhHandle(ring:DisplayObjectContainer):DisplayObject {
        var i:int = mhCluster.numChildren - 1;
        while (i >= 0) {
            var d:DisplayObject = mhCluster.getChildAt(i);
            if (d === ring) {
                return null;
            }
            if (d is Sprite) {
                return d;
            }
            i--;
        }
        return null;
    }
    private static function mhHalf(d:DisplayObject):Number {
        var s:Sprite = d as Sprite;
        if (s != null && s.hitArea != null) {
            return s.hitArea.width / 2;
        }
        return d.width / d.scaleX / 2;
    }
    private static function mhPlace(d:DisplayObject, x0:Number, y0:Number, deg:Number, dist:Number):void {
        var a:Number = deg * Math.PI / 180;
        d.x = Math.round(x0 + Math.cos(a) * dist);
        d.y = Math.round(y0 + Math.sin(a) * dist);
    }
    private static function mhPlacePotion(game:*, ring:DisplayObjectContainer, x0:Number, y0:Number, rA:Number, rS:Number, rD:Number):void {
        var pot:Sprite = ring.getChildAt(5) as Sprite;
        var s2:DisplayObject = ring.getChildAt(1);
        var dash:DisplayObject = ring.getChildAt(6);
        var handle:DisplayObjectContainer = mhHandle(ring) as DisplayObjectContainer;
        var hr:Rectangle = null;
        var rP:Number;
        var ax:Number = s2.x - x0;
        var ay:Number = s2.y - y0;
        var d2:Number = Math.sqrt(ax * ax + ay * ay);
        var dA:Number;
        var dS:Number;
        var c:Number;
        var th:Number;
        var dDash:Number = rA + rD + MH_GAP;
        var need:Number;
        var px:Number = x0;
        var py:Number = y0;
        var deg:Number = MH_DASH_ANGLE;
        var dx:Number;
        var dy:Number;
        var push:Number = 0;
        var ok:Boolean = false;
        if (pot == null) {
            return;
        }
        if (!mvsOpt(game,"mvsPotionSlot")) {
            mhPotOff(ring);
            pot.x = -10000;
            mhPlace(dash, x0, y0, MH_DASH_ANGLE, dDash);
            mhDashDeg = MH_DASH_ANGLE;
            return;
        }
        if (handle != null && handle.numChildren > 1) {
            hr = handle.getChildAt(1).getBounds(ring);
        }
        pot.scaleX = Number(mhClusterPos[5][2]);
        pot.scaleY = Number(mhClusterPos[5][3]);
        rP = mhHalf(pot);
        dA = rA + rP + MH_POT_TOUCH;
        dS = rS + rP + MH_POT_TOUCH;
        need = rP + rD + MH_POT_TOUCH;
        c = d2 > 0 ? (dA * dA + d2 * d2 - dS * dS) / (2 * dA * d2) : 1;
        th = Math.atan2(ay, ax) - Math.acos(Math.max(-1, Math.min(1, c)));
        while (!ok && push <= 40) {
            px = x0 + Math.cos(th) * (dA + push);
            py = y0 + Math.sin(th) * (dA + push);
            deg = MH_DASH_ANGLE;
            while (deg >= 0) {
                dx = x0 + Math.cos(deg * Math.PI / 180) * dDash;
                dy = y0 + Math.sin(deg * Math.PI / 180) * dDash;
                if ((dx - px) * (dx - px) + (dy - py) * (dy - py) >= need * need && (deg == MH_DASH_ANGLE || hr == null || !hr.intersects(new Rectangle(dx - rD - 2, dy - rD - 2, rD * 2 + 4, rD * 2 + 4)))) {
                    ok = true;
                    break;
                }
                deg -= 5;
            }
            if (!ok) {
                push += 4;
            }
        }
        if (!ok) {
            deg = MH_DASH_ANGLE;
        }
        pot.x = Math.round(px);
        pot.y = Math.round(py);
        mhPlace(dash, x0, y0, deg, dDash);
        mhPotDeg = Math.round(th * 180 / Math.PI);
        mhDashDeg = deg;
        mhPotMarks(ring, pot);
    }
    private static function mhPotQty(c:DisplayObjectContainer, depth:int) : void
    {
       var d:DisplayObject = null;
       var tf:TextField = null;
       var grow:Number = NaN;
       var align:String = null;
       var i:int = 0;
       if(c == null || depth > 3)
       {
          return;
       }
       while(i < c.numChildren)
       {
          d = c.getChildAt(i);
          i++;
          tf = d as TextField;
          if(tf != null)
          {
             if(tf.text.length >= 3 && tf.textWidth + 5 > tf.width)
             {
                grow = tf.textWidth + 6 - tf.width;
                align = String(tf.getTextFormat().align);
                if(align == "right")
                {
                   tf.x -= grow;
                }
                else if(align == "center")
                {
                   tf.x -= grow / 2;
                }
                tf.wordWrap = false;
                tf.width += grow;
             }
          }
          else if(d is DisplayObjectContainer)
          {
             mhPotQty(d as DisplayObjectContainer,depth + 1);
          }
       }
    }
    private static function mhPotMarks(ring:DisplayObjectContainer, pot:Sprite):void {
        var hit:DisplayObject = pot.hitArea;
        var r:Rectangle = hit != null ? hit.getBounds(pot) : pot.getBounds(pot);
        var mark:Shape;
        var sock:Shape;
        var g:Graphics;
        if (r.width <= 0) {
            return;
        }
        if (pot.getChildByName("mvsPotRing") == null) {
            mark = new Shape();
            mark.name = "mvsPotRing";
            mark.graphics.lineStyle(2, 0xE6C25A, 1, true);
            mark.graphics.drawRoundRect(r.x - 1, r.y - 1, r.width + 2, r.height + 2, r.width * 0.77, r.height * 0.68);
            pot.addChild(mark);
        }
        sock = ring.getChildByName("mvsPotSocket") as Shape;
        if (sock == null) {
            sock = new Shape();
            sock.name = "mvsPotSocket";
            g = sock.graphics;
            g.lineStyle(2, 0xE6C25A, 0.55, true);
            g.beginFill(0, 0.35);
            g.drawRoundRect(r.x - 1, r.y - 1, r.width + 2, r.height + 2, r.width * 0.77, r.height * 0.68);
            g.endFill();
            g.lineStyle(2, 0xE6C25A, 0.45, true);
            g.drawCircle(r.x + r.width / 2, r.y + r.height * 0.58, r.width * 0.16);
            g.moveTo(r.x + r.width * 0.45, r.y + r.height * 0.42);
            g.lineTo(r.x + r.width * 0.45, r.y + r.height * 0.28);
            g.lineTo(r.x + r.width * 0.55, r.y + r.height * 0.28);
            g.lineTo(r.x + r.width * 0.55, r.y + r.height * 0.42);
            ring.addChild(sock);
        }
        sock.x = pot.x;
        sock.y = pot.y;
        sock.scaleX = pot.scaleX;
        sock.scaleY = pot.scaleY;
        sock.visible = !pot.visible;
       mhPotQty(pot,0);
    }
    private static function mhPotOff(ring:DisplayObjectContainer):void {
        var pot:DisplayObjectContainer;
        var d:DisplayObject;
        if (ring == null) {
            return;
        }
        d = ring.getChildByName("mvsPotSocket");
        if (d != null) {
            ring.removeChild(d);
        }
        pot = ring.numChildren > 5 ? ring.getChildAt(5) as DisplayObjectContainer : null;
        d = pot != null ? pot.getChildByName("mvsPotRing") : null;
        if (d != null) {
            pot.removeChild(d);
        }
    }
    private static function mhLayoutHud(game:*):void {
        var mci:DisplayObjectContainer = game.ui.mcInterface as DisplayObjectContainer;
        var gold:DisplayObject = game.ui.mcInterface.mcGold as DisplayObject;
        var rep:DisplayObject = game.ui.mcInterface.mcRepBar as DisplayObject;
        var xp:DisplayObject = game.ui.mcInterface.mcXPBar as DisplayObject;
        var m:Matrix;
        var gb:Rectangle;
        var r:Rectangle;
        var br:Rectangle;
        var bottom:Number;
        var cx:Number;
        var lowest:Number = 100000;
        var bar:DisplayObject;
        var area:DisplayObject;
        if (gold !== mhGold) {
            mhHudBack(mhGold, mhGoldM);
            mhGold = gold;
            mhGoldM = gold != null ? gold.transform.matrix.clone() : null;
            mhHudTick = 0;
        }
        if (gold == null || mhGoldM == null) {
            return;
        }
        if (!mvsOpt(game,"mvsBigGold")) {
            mhHudBack(gold, mhGoldM);
            return;
        }
        if (mhHudTick++ % 10 != 0) {
            return;
        }
        gold.transform.matrix = mhGoldM;
        gb = gold.getBounds(mci);
        cx = gb.x + gb.width / 2;
        bottom = gb.bottom;
        m = mhGoldM.clone();
        m.a *= MH_GOLD_K;
        m.b *= MH_GOLD_K;
        m.c *= MH_GOLD_K;
        m.d *= MH_GOLD_K;
        gold.transform.matrix = m;
        r = gold.getBounds(mci);
        m.tx += cx - (r.x + r.width / 2);
        m.ty += bottom - r.bottom;
        gold.transform.matrix = m;
        r = gold.getBounds(mci);
        for each (bar in [rep, xp]) {
            if (bar != null && bar.visible) {
                br = bar.getBounds(mci);
                if (br.width > 0 && br.left < r.right && br.right > r.left) {
                    lowest = Math.min(lowest, br.top);
                }
            }
        }
        if (lowest < 100000 && r.bottom > lowest) {
            m.ty -= r.bottom - lowest;
        }
        area = game.ui.mcInterface.areaList as DisplayObject;
        if (area != null && area.visible) {
            gold.transform.matrix = m;
            r = gold.getBounds(mci);
            br = area.getBounds(mci);
            if (br.width > 0 && br.intersects(r)) {
                m.tx -= Math.ceil(r.right - (br.left - 4));
            }
        }
        m.tx = Math.round(m.tx);
        m.ty = Math.round(m.ty);
        gold.transform.matrix = m;
    }
    private static function mhHudBack(d:DisplayObject, m:Matrix):void {
        if (d != null && m != null) {
            d.transform.matrix = m;
        }
    }
    private static function mhUndoHud():void {
        mhHudBack(mhGold, mhGoldM);
        mhGold = null;
        mhGoldM = null;
        mhHudTick = 0;
    }
    public static function hudState():String {
        var out:Object = {"layout":mhApplied};
        var game:*;
        var ring:DisplayObjectContainer;
        var pot:DisplayObject;
        var b:Rectangle;
        var slot:*;
        var act:*;
        var has:Boolean = false;
        var name:* = null;
        var why:* = null;
        var it:*;
        var mci:DisplayObjectContainer;
        var rep:DisplayObject;
        var xp:DisplayObject;
        try {
            game = Main.instance.getGame();
            try {
                slot = game.ui.mcInterface.actBar.getChildByName("i6");
                act = slot != null ? slot.actObj : null;
                has = act != null && (act.ref != "i1" || act.sArg1 != null && String(act.sArg1) != "");
                if (has && act.sArg1 != null) {
                    for each (it in game.world.myAvatar.items) {
                        if (String(it.ItemID) == String(act.sArg1)) {
                            name = String(it.sName);
                            break;
                        }
                    }
                }
            } catch (e1:Error) {
                mvsNote("hudState slot", e1);
            }
            if (mhCluster != null && mhCluster.numChildren > 1) {
                ring = mhCluster.getChildAt(1) as DisplayObjectContainer;
                if (ring != null && ring.numChildren > 6) {
                    pot = ring.getChildAt(5);
                }
            }
            if (!mhApplied) {
                why = "Mobile Layout is not applied";
            } else if (game != null && !mvsOpt(game,"mvsPotionSlot")) {
                why = "mvsPotionSlot is off (potion stays in the bar)";
            } else if (pot == null) {
                why = "skill cluster not found";
            } else if (!mhCluster.visible) {
                why = "skill cluster hidden";
            } else if (!ring.visible) {
                why = "skill cluster collapsed";
            } else if (!has) {
                why = "no potion equipped (empty socket shown)";
            } else if (!pot.visible) {
                why = "the game has not shown it yet";
            }
            b = pot != null && pot.stage != null ? pot.getBounds(pot.stage) : null;
            out.potion = {
                "hasItem":has,
                "item":name,
                "hidden":why,
                "visible":(pot != null && pot.visible),
                "socket":(ring != null && ring.getChildByName("mvsPotSocket") != null && ring.getChildByName("mvsPotSocket").visible),
                "ring":(pot != null && (pot as DisplayObjectContainer).getChildByName("mvsPotRing") != null),
                "x":(b != null ? Math.round(b.x) : null),
                "y":(b != null ? Math.round(b.y) : null),
                "w":(b != null ? Math.round(b.width) : null),
                "h":(b != null ? Math.round(b.height) : null),
                "deg":mhPotDeg,
                "dashDeg":mhDashDeg
            };
            out.actBarHidden = mhBar != null && !mhBar.visible;
            mci = game != null && game.ui != null ? game.ui.mcInterface as DisplayObjectContainer : null;
            if (mci != null && mci.stage != null) {
                rep = game.ui.mcInterface.mcRepBar as DisplayObject;
                xp = game.ui.mcInterface.mcXPBar as DisplayObject;
                out.gold = {"scale":(mhGold != null && mhGoldM != null ? Math.round(mhGold.transform.matrix.a / mhGoldM.a * 100) / 100 : 1)};
                if (mhGold != null && mhGold.stage != null) {
                    b = mhGold.getBounds(mci.stage);
                    out.gold.x = Math.round(b.x);
                    out.gold.y = Math.round(b.y);
                    out.gold.w = Math.round(b.width);
                    out.gold.h = Math.round(b.height);
                    out.gold.centerX = Math.round((b.x + b.width / 2) * 10) / 10;
                }
                if (rep != null && xp != null) {
                    out.gold.barsCenterX = Math.round((rep.getBounds(mci.stage).left + xp.getBounds(mci.stage).right) * 5) / 10;
                    out.gold.gapCenterX = Math.round((rep.getBounds(mci.stage).right + xp.getBounds(mci.stage).left) * 5) / 10;
                }
            }
            return JSON.stringify(out);
        } catch (e:Error) {
            mvsNote("hudState", e);
        }
        return "null";
    }
    public static function uiPreset(name:String):String {
        var game:*;
        if (name != "recommended" && name != "stock") {
            return "unknown";
        }
        mhPresetPending = name;
        try {
            game = Main.instance.getGame();
            if (mhPresetApply(game)) {
                return "applied";
            }
        } catch (e:Error) {
            mvsNote("uiPreset", e);
        }
        return "pending";
    }
    private static function mhPresetApply(game:*):Boolean {
        var on:Boolean;
        var o:Array;
        if (mhPresetPending == null || game == null || game.litePreference == null || game.litePreference.data == null || game.litePreference.data.dOptions == null) {
            return false;
        }
        on = mhPresetPending == "recommended";
        mhPresetPending = null;
        for each (o in MH_OPTS) {
            if (o[0] == "mvsUi" || MVS_UI_KEYS[o[0]] === true || on && MH_PRESET_EXTRA[o[0]] === true) {
                mhOptSet(game, o, on);
            }
        }
        return true;
    }
    public static function uiOptions():String {
        var game:*;
        var stored:Object = {};
        var eff:Object = {};
        var ready:Boolean = false;
        var o:Array;
        try {
            game = Main.instance.getGame();
            ready = game != null && game.litePreference != null && game.litePreference.data != null && game.litePreference.data.dOptions != null;
            for each (o in MH_OPTS) {
                stored[o[0]] = ready ? mvsOptRaw(game, o[0]) : MH_DEFAULT_OFF[o[0]] !== true;
                eff[o[0]] = ready ? mvsOpt(game, o[0]) : null;
            }
            return JSON.stringify({
                "ready":ready,
                "pending":mhPresetPending,
                "options":stored,
                "effective":eff
            });
        } catch (e:Error) {
            mvsNote("uiOptions", e);
        }
        return "null";
    }
    private static function mhUndoSkills():void {
        if (mhCluster == null || mhClusterPos == null) {
            return;
        }
        var ring:DisplayObjectContainer = mhCluster.getChildAt(1) as DisplayObjectContainer;
        var i:int = 0;
        while (ring != null && i < 7 && i < ring.numChildren) {
            var d:DisplayObject = ring.getChildAt(i);
            d.x = mhClusterPos[i][0];
            d.y = mhClusterPos[i][1];
            d.scaleX = mhClusterPos[i][2];
            d.scaleY = mhClusterPos[i][3];
            i++;
        }
        mhPotOff(ring);
        if (ring != null) {
            var handle:DisplayObject = mhHandle(ring);
            ring.y = 0;
            if (handle != null) {
                handle.y = 0;
            }
        }
        mhCluster = null;
        mhClusterPos = null;
    }
    private static function mhFind(c:DisplayObjectContainer, cls:String, depth:int):DisplayObjectContainer {
        if (c == null) {
            return null;
        }
        var i:int = 0;
        while (i < c.numChildren) {
            var d:DisplayObject = c.getChildAt(i);
            if (getQualifiedClassName(d) == cls) {
                return d as DisplayObjectContainer;
            }
            if (depth < 2 && d is DisplayObjectContainer) {
                var f:DisplayObjectContainer = mhFind(d as DisplayObjectContainer, cls, depth + 1);
                if (f != null) {
                    return f;
                }
            }
            i++;
        }
        return null;
    }
    private static function mhStep(v:*):int {
        var n:int = int(v);
        return n >= 0 && n < MH_STEPS.length ? n : 0;
    }
    private static function mhPortraits(game:*):void {
        var data:* = game.litePreference.data;
        var p:DisplayObject = game.ui.mcPortrait as DisplayObject;
        var t:DisplayObject = game.ui.mcPortraitTarget as DisplayObject;
        if (p != null) {
            if (p !== mhPort) {
                mhPort = p;
                mhPortX = p.x;
                mhPortY = p.y;
            }
            var sp:Number = MH_STEPS[mhStep(data.mvsPortP)];
            if (sp > 0) {
                p.scaleX = p.scaleY = sp;
                p.x = mhPortX;
                p.y = mhPortY;
            } else {
                p.x = -5000;
            }
            mhBtnP = mhButton(game, mhBtnP, "mvsPortBtnP", p, false);
            mhBtnP.x = sp > 0 ? mhPortX + 188 * sp : 16;
            mhBtnP.y = sp > 0 ? mhPortY + 81 * sp + 13 : 16;
            mhGlyph(mhBtnP, mhStep(data.mvsPortP));
        }
        if (t != null) {
            if (t !== mhTarget) {
                mhTarget = t;
                mhTargetX = t.x;
                mhTargetY = t.y;
                mhTargetW = t.width / t.scaleX;
            }
            var st:Number = MH_STEPS[mhStep(data.mvsPortT)];
            var tx:Number = mhTargetX;
            if (p != null && p.x > -1000) {
                tx = Math.max(tx, Math.round(p.x + p.width + 6));
            }
            if (st > 0) {
                t.scaleX = t.scaleY = st;
                t.x = tx;
                t.y = mhTargetY;
            } else {
                t.x = -5000;
            }
            mhBtnT = mhButton(game, mhBtnT, "mvsPortBtnT", t, true);
            mhBtnT.visible = t.visible;
            mhBtnT.x = st > 0 ? t.x + 26 * st : tx + 16;
            mhBtnT.y = st > 0 ? mhTargetY + 82 * st + 13 : 16;
            mhGlyph(mhBtnT, mhStep(data.mvsPortT));
        }
        mhAuraIcons(game, p, t);
    }
    private static function mhAuraIcons(game:*, p:DisplayObject, t:DisplayObject):void {
        var opts:* = game.litePreference.data.dOptions;
        var pa:DisplayObject = game.pAurasUI as DisplayObject;
        if (pa != null && p != null && (opts == null || opts.posAurasP == null)) {
            pa.x = 130;
            pa.y = p.x > -1000 ? Math.max(100, Math.round(p.y + 96 * p.scaleY + 4)) : 30;
        }
        var ta:DisplayObject = game.tAurasUI as DisplayObject;
        if (ta != null && t != null && (opts == null || opts.posAurasT == null)) {
            if (t.x > -1000) {
                ta.x = Math.round(t.x + 85 * t.scaleX);
                ta.y = Math.max(104, Math.round(t.y + 82 * t.scaleY + 6));
            } else {
                ta.x = 320;
                ta.y = 30;
            }
        }
    }
    private static function mhButton(game:*, btn:Sprite, name:String, over:DisplayObject, target:Boolean):Sprite {
        var ui:DisplayObjectContainer = game.ui as DisplayObjectContainer;
        if (btn == null) {
            btn = new Sprite();
            btn.name = name;
            btn.buttonMode = true;
            btn.mouseChildren = false;
            var hit:Sprite = new Sprite();
            hit.graphics.beginFill(0, 0);
            hit.graphics.drawCircle(0, 0, 22);
            hit.graphics.endFill();
            hit.mouseEnabled = false;
            btn.addChild(hit);
            btn.hitArea = hit;
            var face:Shape = new Shape();
            face.name = "face";
            btn.addChild(face);
            btn.addEventListener(MouseEvent.CLICK, target ? mhTapTarget : mhTapPlayer, false, 0, true);
        }
        var want:int = over.parent === ui ? ui.getChildIndex(over) + 1 : ui.numChildren;
        if (btn.parent !== ui) {
            ui.addChildAt(btn, Math.min(want, ui.numChildren));
        } else if (ui.getChildIndex(btn) < want - 1) {
            ui.setChildIndex(btn, Math.min(want - 1, ui.numChildren - 1));
        }
        return btn;
    }
    private static function mhGlyph(btn:Sprite, step:int):void {
        var face:Shape = btn.getChildByName("face") as Shape;
        if (face == null || mhDrawn[btn] === step) {
            return;
        }
        mhDrawn[btn] = step;
        var g:Graphics = face.graphics;
        g.clear();
        g.lineStyle(1.5, 0xC9A24A, 1);
        g.beginFill(0x1A1410, 0.9);
        g.drawCircle(0, 0, 11);
        g.endFill();
        g.lineStyle(2.5, 0xFFFFFF, 1);
        if (step == 3) {
            g.moveTo(-5, 0);
            g.lineTo(5, 0);
            g.moveTo(0, -5);
            g.lineTo(0, 5);
        } else if (step == 2) {
            g.moveTo(-4, -4);
            g.lineTo(4, 4);
            g.moveTo(4, -4);
            g.lineTo(-4, 4);
        } else {
            g.moveTo(-5, 0);
            g.lineTo(5, 0);
        }
    }
    private static function mhTapPlayer(e:MouseEvent):void {
        mhCycle("mvsPortP");
    }
    private static function mhTapTarget(e:MouseEvent):void {
        mhCycle("mvsPortT");
    }
    private static function mhCycle(key:String):void {
        try {
            var game:* = skua.Main.instance.getGame();
            var data:* = game.litePreference.data;
            data[key] = (mhStep(data[key]) + 1) % MH_STEPS.length;
            game.litePreference.flush();
        } catch (e:Error) {
        }
    }
    private static function mhUndoPortraits():void {
        if (mhPort != null) {
            mhPort.scaleX = mhPort.scaleY = 1;
            mhPort.x = mhPortX;
            mhPort.y = mhPortY;
        }
        if (mhTarget != null) {
            mhTarget.scaleX = mhTarget.scaleY = 1;
            mhTarget.x = mhTargetX;
            mhTarget.y = mhTargetY;
        }
        for each (var b:Sprite in [mhBtnP, mhBtnT]) {
            if (b != null && b.parent != null) {
                b.parent.removeChild(b);
            }
        }
        mhPort = mhTarget = null;
    }
    public static function mhAuraIcon(link:String, size:int):String {
        try {
            var game:* = skua.Main.instance.getGame();
            if (link.indexOf(",") > -1) {
                var parts:Array = link.split(",");
                link = String(parts[parts.length - 1]);
            }
            size = Math.max(8, Math.min(64, size));
            var c:Class = game.world.getClass(link) as Class;
            if (c == null) {
                return "";
            }
            var d:DisplayObject = new c() as DisplayObject;
            if (d is MovieClip) {
                MovieClip(d).gotoAndStop(1);
            }
            var r:Rectangle = d.getBounds(d);
            if (!(r.width > 0 && r.height > 0)) {
                return "";
            }
            var k:Number = size / Math.max(r.width, r.height);
            var m:Matrix = new Matrix(k, 0, 0, k, -r.x * k + (size - r.width * k) / 2, -r.y * k + (size - r.height * k) / 2);
            var bmd:BitmapData = new BitmapData(size, size, true, 0);
            bmd.draw(d, m, null, null, null, true);
            var px:ByteArray = bmd.getPixels(bmd.rect);
            bmd.dispose();
            return size + ":" + mhBase64(px);
        } catch (e:Error) {
        }
        return "";
    }
    private static const MH_B64:String = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
    private static function mhBase64(b:ByteArray):String {
        var out:Array = [];
        var i:int = 0;
        var n:int = b.length;
        while (i < n) {
            var b0:int = b[i];
            var b1:int = i + 1 < n ? b[i + 1] : 0;
            var b2:int = i + 2 < n ? b[i + 2] : 0;
            out.push(MH_B64.charAt(b0 >> 2), MH_B64.charAt(((b0 & 3) << 4) | (b1 >> 4)),
                i + 1 < n ? MH_B64.charAt(((b1 & 15) << 2) | (b2 >> 6)) : "=",
                i + 2 < n ? MH_B64.charAt(b2 & 63) : "=");
            i += 3;
        }
        return out.join("");
    }
    private static function mhRestore(game:*):void {
        mhApplied = false;
        try {
            mhUndoBar();
            if (mhMenu != null) {
                mhMenu.visible = true;
            }
            if (mhArea != null) {
                mhArea.y = mhAreaY;
            }
            if (mhTray != null) {
                mhTray.x = mhTray.y = 0;
            }
            mhUndoSkills();
            mhUndoHud();
            mhUndoPortraits();
            var opts:* = game.litePreference.data.dOptions;
            if (game.pAurasUI != null && (opts == null || opts.posAurasP == null)) {
                game.pAurasUI.x = 130;
                game.pAurasUI.y = 100;
            }
            if (game.tAurasUI != null && (opts == null || opts.posAurasT == null)) {
                game.tAurasUI.x = 320;
                game.tAurasUI.y = 104;
            }
        } catch (e:Error) {
        }
    }
}
}
