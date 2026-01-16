using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


public class ChatMessage
{
    public string Text { get; }
    public bool IsMine { get; }

    public ChatMessage(string text, bool isMine)
    {
        Text = text;
        IsMine = isMine;
    }
}
