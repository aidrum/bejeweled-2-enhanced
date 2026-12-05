namespace Sexy;

// HelpScreen demonstration/text geometry, complete ARMv7 0x0002a618.
// These fields retain unused rows/columns between panels, as the target does.
public sealed class NativeHelpGrid
{
    public readonly int[] Columns=new int[5]; // +0x138..0x148
    public readonly int[] Rows=new int[4]; // +0x14c..0x158
    public NativeSourceRect TextFrame; // +0x15c..0x168
    public void Setup(int panel,int width,int height,int appWidth,Func<int> fontHeight)
    {
        if(unchecked((uint)panel)>12)return;
        TextFrame=TextFrame with{Width=appWidth};int line=fontHeight();
        int lines=panel==11?10:panel is 4 or 5 or 10?4:panel==1?3:2;
        int columns=panel is 5 or 11?1:panel is 2 or 9?4:panel==3?5:3;
        int top=panel==9?128:panel==11?48:88;
        int textHeight=unchecked(line*lines);
        int row=unchecked((int)((float)unchecked(height-top-textHeight)/2.3f));
        TextFrame=new(unchecked(width-appWidth)/2,unchecked(row+top),appWidth,textHeight);
        int first=unchecked(width-columns*40)/2;Columns[0]=first;
        for(int i=1;i<columns;i++)Columns[i]=unchecked(first+i*40);
        Rows[0]=row;if(panel!=11)Rows[1]=unchecked(row+40);if(panel==9)Rows[2]=unchecked(row+80);
    }
}
