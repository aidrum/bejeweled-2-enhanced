using System.Globalization;
using System.Text;

namespace Sexy;

// Actual BlitzOfflineWidget ctor0xee320, refresh0xeeb04 and Draw0xee560.
// This is the lobby's child+0x108, not a replacement offline menu/screen.
public sealed class NativeBlitzOfflineRow
{
    public string Name=""; // +0x114 native UTF-32 wstring.
    public int Score; // +0x118.
    public object? Avatar; // +0x11c, borrowed account image.
    public void Refresh(NativeBlitzAccount account)
    {
        int index=account.LocalLeaderboardIndex;
        Name=account.LeaderboardName(index);Score=account.LeaderboardScore(index);Avatar=account.LeaderboardAvatar(index);
    }
    public void Draw(int width,int height,BlitzBoardDrawCalls c,Action baseDraw,Action<object,int,int> drawAvatar)
    {
        baseDraw();c.Color(new(0,0,0,0xa7));c.Fill(new(0,0,width,height));c.Color(c.White);
        const uint gold=0x2f5eb4,corner=0x2f6014,font=0x2f6310;
        int[] units=Name.EnumerateRunes().Select(r=>r.Value).ToArray();
        string name=units.Length<22?Name:string.Concat(units.Take(21).Select(char.ConvertFromUtf32))+"...";
        string score=Score<1?"NO SCORE THIS WEEK":Score.ToString("N0",CultureInfo.InvariantCulture);
        c.Font(font);c.Image(gold,0,0);
        if(Avatar is {} avatar)drawAvatar(avatar,28,6);
        var size=c.ImageSize(corner);c.Image(corner,unchecked(78-size.X),unchecked(56-size.Y));
        int rankX=unchecked(14-c.MeasureText(font,"1")/2);
        c.Color(new(255,255,255,255));c.Text("1",rankX,38);c.Text(name,99,27);c.Text(score,99,49);
    }
}
