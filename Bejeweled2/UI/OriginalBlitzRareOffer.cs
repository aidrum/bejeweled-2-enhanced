using Microsoft.Xna.Framework;

namespace Sexy;

// Presentation adaptation of iOS 1.5.5 RaregemDisplay/HarvestDisplay.
// Original title/offer/button artwork, descriptions and sound routing; the
// retired share/store services are omitted; harvesting spends local coins.
public sealed class OriginalBlitzRareOffer : Widget,ButtonListener
{
    private readonly Bejeweled2App app;
    private readonly BlitzRareGem gem;
    private readonly Action<bool> completed;
    private readonly OriginalBitmapButton harvest,abandon;
    private readonly OriginalFancyTextWidget description=new(Res.FONT_TINY_TEXT);
    private readonly RareCoinCounter coins;
    private int ticks,exitTick=-1;private bool accepted;
    private int artX,artY,nameX,nameY,textX,textY;
    private TRect previousDisplay;
    public override bool? UseArtworkOverrides=>false;
    private string Offer=>gem switch{BlitzRareGem.Moonstone=>"MOONSTONE_OFFER_SCREEN",BlitzRareGem.Catseye=>"CATSEYE_OFFER_SCREEN",_=>"PRISM_OFFER_SCREEN"};
    private string Title=>gem switch{BlitzRareGem.Moonstone=>"TITLE_MOONSTONE",BlitzRareGem.Catseye=>"TITLE_CATSEYE",_=>"TITLE_PHOENIX_1"};
    private string Body=>gem switch
    {
        BlitzRareGem.Moonstone=>"What a find! These glowing lunar fragments fall to earth only once in a century. Harvest one to unleash three potent Star Gems in your very next game.",
        BlitzRareGem.Catseye=>"Found deep below the Earth, these amber stones cage a wild feline energy aching to be free! The power will be unleashed at the end of your next game.",
        _=>"Call six Phoenix Prisms in your next game! Match them with any color to unleash a fiery shockwave and earn point bonuses.  A lucky few will find Gold Coins!"
    }; // Original UTF-32 strings initialized by 0xf6418.
    public OriginalBlitzRareOffer(Bejeweled2App app,BlitzRareGem gem,Action<bool> completed)
    {
        this.app=app;this.gem=gem;this.completed=completed;mZOrder=100;mPriority=1;mClip=false;
        harvest=new(1,this,BlitzRareResources.Image("RG_BTN_GREEN"),BlitzRareResources.Image("RG_BTN_GREEN_SELECTED"));
        abandon=new(0,this,BlitzRareResources.Image("RG_BTN_CANCEL"),BlitzRareResources.Image("RG_BTN_CANCEL_SELECTED"));
        harvest.AddWidget(new HarvestLabel(gem,harvest.mWidth,harvest.mHeight,()=>harvest.Motion.Opacity));
        abandon.AddWidget(new RareLabel("RG_LABEL_ABANDON",abandon.mWidth,abandon.mHeight,()=>abandon.Motion.Opacity));
        coins=new(app);AddWidget(coins);
        AddWidget(harvest);AddWidget(abandon);description.mMouseVisible=false;AddWidget(description);LayoutOffer();
    }
    public void Present()
    {
        app.mWidgetManager.AddWidget(this);app.mWidgetManager.AddBaseModal(this);app.ModalOpen();
        BlitzRareResources.Sound(gem switch{BlitzRareGem.Moonstone=>"MOONSTONE_APPEARS",BlitzRareGem.Catseye=>"LC_RECEIVE",_=>"PHOENIX_FLARE"});
        harvest.FadeIn(0,.2f);abandon.FadeIn(0,.2f);description.FadeIn(0,.2f);coins.FadeIn(0,.2f);
    }
    private void LayoutOffer()
    {
        Resize(0,0,app.mWidth,app.mHeight);previousDisplay=app.DisplayRect;bool landscape=mWidth>mHeight;
        var art=BlitzRareResources.Image(Offer);var name=BlitzRareResources.Image(Title);
        int extra=gem==BlitzRareGem.PhoenixPrism?40:0;
        if(landscape)
        {
            artX=mWidth/4-art.mWidth/2;artY=(mHeight-art.mHeight-name.mHeight-extra)/2;
            nameX=mWidth/4-name.mWidth/2;nameY=artY+art.mHeight;
            textX=mWidth/2+8;textY=48;description.Resize(textX,textY,mWidth/2-24,110);
            harvest.CenterAt(mWidth*3/4,mHeight-108);abandon.CenterAt(mWidth*3/4,mHeight-60);
            coins.Move(mWidth*3/4-coins.mWidth/2,mHeight-34);
        }
        else
        {
            int top=(mHeight-460)/2;artX=(mWidth-art.mWidth)/2;artY=top+48;
            nameX=(mWidth-name.mWidth)/2;nameY=artY+art.mHeight;
            textX=24;textY=nameY+name.mHeight+extra+4;description.Resize(textX,textY,mWidth-48,112);
            harvest.CenterAt(mWidth/2,top+365);abandon.CenterAt(mWidth/2,top+414);
            coins.Move(mWidth/2-coins.mWidth/2,top+435);
        }
        var text=new NativeFancyText{Width=description.mWidth,Height=description.mHeight};text.Clear();
        text.Font=OriginalFancyTextWidget.Metrics(0,Res.FONT_TINY_TEXT);text.Alignment=0;text.Color=new(255,255,255,255);
        text.AddWrappedText(Body,0);text.NewLine(0);text.ComposeFinish(1);description.Composition=text;
    }
    public override void Update()
    {
        ticks++;
        if(mWidth!=app.mWidth||mHeight!=app.mHeight||previousDisplay!=app.DisplayRect)LayoutOffer();
        if(exitTick>=0&&ticks-exitTick>=20)
        {
            app.mWidgetManager.RemoveBaseModal(this);app.mWidgetManager.RemoveWidget(this);app.ModalClose();
            completed(accepted);app.SafeDeleteWidget(this);return;
        }
        MarkDirty();
    }
    public override void Draw(Graphics g)
    {
        float alpha=exitTick<0?Math.Min(ticks/20f,1f):Math.Max(1f-(ticks-exitTick)/20f,0f);
        g.SetDrawMode(0);g.SetColor(new Color(0,0,0,(int)(alpha*180f)));g.FillRect(app.DisplayRect);
        g.SetDrawMode(0);g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,(int)(alpha*255f)));
        g.DrawImageBox(app.DisplayRect,BlitzRareResources.Image("RARE_PANEL"));
        var title=BlitzRareResources.Image("TITLE_RARE_GEM");g.DrawImage(title,(mWidth-title.mWidth)/2,(mHeight>mWidth?(mHeight-460)/2:0)+8);
        g.DrawImage(BlitzRareResources.Image(Offer),artX,artY);g.DrawImage(BlitzRareResources.Image(Title),nameX,nameY);
        if(gem==BlitzRareGem.PhoenixPrism){var second=BlitzRareResources.Image("TITLE_PHOENIX_2");g.DrawImage(second,(mWidth>mHeight?mWidth/4:mWidth/2)-second.mWidth/2,nameY+40);}
        g.SetColorizeImages(false);
    }
    public void Back()=>ButtonDepress(0);
    public void ButtonDepress(int id)
    {
        if(exitTick>=0||ticks<20)return;
        // Native0xf47a4 leaves the offer open when HarvestRareGem fails.
        // There is no retired coin-store redirect in this offline host.
        if(id==1&&!app.TryHarvestRareGem(gem))
        {app.PlaySample(Res.SOUND_BOOST_BAD_CLICK);app.ShowBoardAlert(new(43,"Not enough Coins.",1002,"OK"));return;}
        accepted=id==1;exitTick=ticks;harvest.SetDisabled(true);abandon.SetDisabled(true);
        harvest.FadeOut(0,.2f);abandon.FadeOut(0,.2f);description.FadeOut(0,.2f);coins.FadeOut(0,.2f);
        if(accepted)BlitzRareResources.Sound(gem switch{BlitzRareGem.Moonstone=>"MOONSTONE_HARVEST",BlitzRareGem.Catseye=>"LC_HARVEST",_=>"PHOENIX_HARVEST"});
        else if(gem==BlitzRareGem.Catseye)BlitzRareResources.Sound("LC_CANCEL");
    }
    public void ButtonPress(int id)=>app.PlaySample(Res.SOUND_CLICK);
    public void ButtonPress(int id,int clicks)=>ButtonPress(id);
    public void ButtonDownTick(int id){}
    public void ButtonMouseEnter(int id){}
    public void ButtonMouseLeave(int id){}
    public void ButtonMouseMove(int id,int x,int y){}
    private sealed class RareLabel : Widget
    {
        private readonly string name;
        private readonly Func<float> opacity;
        public RareLabel(string name,int width,int height,Func<float> opacity){this.name=name;this.opacity=opacity;mMouseVisible=false;Resize(0,0,width,height);}
        public override void Draw(Graphics g){var image=BlitzRareResources.Image(name);g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,(int)(opacity()*255)));g.DrawImage(image,(mWidth-image.mWidth)/2,(mHeight-image.mHeight)/2);g.SetColorizeImages(false);}
    }
    private sealed class HarvestLabel : Widget
    {
        private readonly int price;
        private readonly Func<float> opacity;
        public HarvestLabel(BlitzRareGem gem,int width,int height,Func<float> opacity)
        {this.opacity=opacity;price=OfflineBlitzFeatures.RareGemPrice(gem);mMouseVisible=false;Resize(0,0,width,height);}
        public override void Draw(Graphics g)
        {
            // 1.5.5 PodHarvestButton0x46e2c / PodSpecialButton0x46b10.
            // Heading uses the top quarter; white FONT_TEXT price follows
            // the coin at half-height, with literal0.1f coin-width spacing.
            int alpha=(int)(opacity()*255);
            var image=BlitzRareResources.Image("RG_LABEL_HARVEST");g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,alpha));
            g.DrawImage(image,(mWidth-image.mWidth)/2,(mHeight-image.mHeight)/4+3);
            var coin=Res.IMAGE_BOOST_LARGE_COIN;var font=Res.FONT_TEXT;
            string text=price.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
            int gap=(int)(coin.mWidth*.1f),x=(mWidth>>1)-((coin.mWidth+font.StringWidth(text)+gap)>>1),y=mHeight>>1;
            g.DrawImage(coin,x,y);g.SetColorizeImages(false);g.SetFont(font);g.DrawString(text,x+coin.mWidth+gap,y+font.GetAscent());
        }
    }
    // 1.5.5 CoinsCounter0xe01e0 / Draw0xe05f4, short native strip.
    // Its retired Add Coins control is omitted; the coin group is centered.
    private sealed class RareCoinCounter : OriginalInterfaceControl
    {
        private readonly Bejeweled2App app;
        public RareCoinCounter(Bejeweled2App app)
        {this.app=app;var image=BlitzRareResources.Image("ADD_COINS_BACKGROUND_SHORT");Resize(0,0,image.mWidth,image.mHeight);mMouseVisible=false;}
        public override void Draw(Graphics g)
        {
            int alpha=(int)(Motion.Opacity*255);g.SetColorizeImages(true);g.SetColor(new Color(255,255,255,alpha));
            g.DrawImage(BlitzRareResources.Image("ADD_COINS_BACKGROUND_SHORT"),0,0);
            var coin=Res.IMAGE_BOOST_LARGE_COIN;var font=Res.FONT_TINY_TEXT;
            string text=app.BlitzAccount.AvailableCoins().ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
            int x=(mWidth>>1)-((coin.mWidth+(coin.mWidth>>1)+font.StringWidth(text))>>1);
            g.SetColor(new Color(255,255,0,alpha));g.DrawImage(coin,x,4);g.SetColorizeImages(false);g.SetFont(font);
            g.DrawString(text,x+coin.mWidth+(coin.mWidth>>2),4+font.GetHeight());
        }
    }
}
