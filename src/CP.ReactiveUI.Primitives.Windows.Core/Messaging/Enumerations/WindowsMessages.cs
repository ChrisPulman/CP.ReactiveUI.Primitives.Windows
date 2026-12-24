// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations;

/// <summary>Defines Windows message identifiers.</summary>
public enum WindowsMessages
{
    /// <summary>The WM_NULL value.</summary>
    WM_NULL = 0,

    /// <summary>The WM_CREATE value.</summary>
    WM_CREATE = 1,

    /// <summary>The WM_DESTROY value.</summary>
    WM_DESTROY = 2,

    /// <summary>The WM_MOVE value.</summary>
    WM_MOVE = 3,

    /// <summary>The WM_SIZE value.</summary>
    WM_SIZE = 5,

    /// <summary>The WM_ACTIVATE value.</summary>
    WM_ACTIVATE = 6,

    /// <summary>The WM_SETFOCUS value.</summary>
    WM_SETFOCUS = 7,

    /// <summary>The WM_KILLFOCUS value.</summary>
    WM_KILLFOCUS = 8,

    /// <summary>The WM_ENABLE value.</summary>
    WM_ENABLE = 10,

    /// <summary>The WM_SETREDRAW value.</summary>
    WM_SETREDRAW = 11,

    /// <summary>The WM_SETTEXT value.</summary>
    WM_SETTEXT = 12,

    /// <summary>The WM_GETTEXT value.</summary>
    WM_GETTEXT = 13,

    /// <summary>The WM_GETTEXTLENGTH value.</summary>
    WM_GETTEXTLENGTH = 14,

    /// <summary>The WM_PAINT value.</summary>
    WM_PAINT = 15,

    /// <summary>The WM_CLOSE value.</summary>
    WM_CLOSE = 16,

    /// <summary>The WM_QUERYENDSESSION value.</summary>
    WM_QUERYENDSESSION = 17,

    /// <summary>The WM_QUIT value.</summary>
    WM_QUIT = 18,

    /// <summary>The WM_QUERYOPEN value.</summary>
    WM_QUERYOPEN = 19,

    /// <summary>The WM_ERASEBKGND value.</summary>
    WM_ERASEBKGND = 20,

    /// <summary>The WM_SYSCOLORCHANGE value.</summary>
    WM_SYSCOLORCHANGE = 21,

    /// <summary>The WM_ENDSESSION value.</summary>
    WM_ENDSESSION = 22,

    /// <summary>The WM_SHOWWINDOW value.</summary>
    WM_SHOWWINDOW = 24,

    /// <summary>The WM_WININICHANGE value.</summary>
    WM_WININICHANGE = 26,

    /// <summary>The WM_SETTINGCHANGE value.</summary>
    WM_SETTINGCHANGE = WM_WININICHANGE,

    /// <summary>The WM_DEVMODECHANGE value.</summary>
    WM_DEVMODECHANGE = 27,

    /// <summary>The WM_ACTIVATEAPP value.</summary>
    WM_ACTIVATEAPP = 28,

    /// <summary>The WM_FONTCHANGE value.</summary>
    WM_FONTCHANGE = 29,

    /// <summary>The WM_TIMECHANGE value.</summary>
    WM_TIMECHANGE = 30,

    /// <summary>The WM_CANCELMODE value.</summary>
    WM_CANCELMODE = 31,

    /// <summary>The WM_SETCURSOR value.</summary>
    WM_SETCURSOR = 32,

    /// <summary>The WM_MOUSEACTIVATE value.</summary>
    WM_MOUSEACTIVATE = 33,

    /// <summary>The WM_CHILDACTIVATE value.</summary>
    WM_CHILDACTIVATE = 34,

    /// <summary>The WM_QUEUESYNC value.</summary>
    WM_QUEUESYNC = 35,

    /// <summary>The WM_GETMINMAXINFO value.</summary>
    WM_GETMINMAXINFO = 36,

    /// <summary>The WM_PAINTICON value.</summary>
    WM_PAINTICON = 38,

    /// <summary>The WM_ICONERASEBKGND value.</summary>
    WM_ICONERASEBKGND = 39,

    /// <summary>The WM_NEXTDLGCTL value.</summary>
    WM_NEXTDLGCTL = 40,

    /// <summary>The WM_SPOOLERSTATUS value.</summary>
    WM_SPOOLERSTATUS = 42,

    /// <summary>The WM_DRAWITEM value.</summary>
    WM_DRAWITEM = 43,

    /// <summary>The WM_MEASUREITEM value.</summary>
    WM_MEASUREITEM = 44,

    /// <summary>The WM_DELETEITEM value.</summary>
    WM_DELETEITEM = 45,

    /// <summary>The WM_VKEYTOITEM value.</summary>
    WM_VKEYTOITEM = 46,

    /// <summary>The WM_CHARTOITEM value.</summary>
    WM_CHARTOITEM = 47,

    /// <summary>The WM_SETFONT value.</summary>
    WM_SETFONT = 48,

    /// <summary>The WM_GETFONT value.</summary>
    WM_GETFONT = 49,

    /// <summary>The WM_SETHOTKEY value.</summary>
    WM_SETHOTKEY = 50,

    /// <summary>The WM_GETHOTKEY value.</summary>
    WM_GETHOTKEY = 51,

    /// <summary>The WM_QUERYDRAGICON value.</summary>
    WM_QUERYDRAGICON = 55,

    /// <summary>The WM_COMPAREITEM value.</summary>
    WM_COMPAREITEM = 57,

    /// <summary>The WM_GETOBJECT value.</summary>
    WM_GETOBJECT = 61,

    /// <summary>The WM_COMPACTING value.</summary>
    WM_COMPACTING = 65,

    /// <summary>The WM_COMMNOTIFY value.</summary>
    WM_COMMNOTIFY = 68,

    /// <summary>The WM_WINDOWPOSCHANGING value.</summary>
    WM_WINDOWPOSCHANGING = 70,

    /// <summary>The WM_WINDOWPOSCHANGED value.</summary>
    WM_WINDOWPOSCHANGED = 71,

    /// <summary>The WM_POWER value.</summary>
    WM_POWER = 72,

    /// <summary>The WM_COPYDATA value.</summary>
    WM_COPYDATA = 74,

    /// <summary>The WM_CANCELJOURNAL value.</summary>
    WM_CANCELJOURNAL = 75,

    /// <summary>The WM_NOTIFY value.</summary>
    WM_NOTIFY = 78,

    /// <summary>The WM_INPUTLANGCHANGEREQUEST value.</summary>
    WM_INPUTLANGCHANGEREQUEST = 80,

    /// <summary>The WM_INPUTLANGCHANGE value.</summary>
    WM_INPUTLANGCHANGE = 81,

    /// <summary>The WM_TCARD value.</summary>
    WM_TCARD = 82,

    /// <summary>The WM_HELP value.</summary>
    WM_HELP = 83,

    /// <summary>The WM_USERCHANGED value.</summary>
    WM_USERCHANGED = 84,

    /// <summary>The WM_NOTIFYFORMAT value.</summary>
    WM_NOTIFYFORMAT = 85,

    /// <summary>The WM_CONTEXTMENU value.</summary>
    WM_CONTEXTMENU = 123,

    /// <summary>The WM_STYLECHANGING value.</summary>
    WM_STYLECHANGING = 124,

    /// <summary>The WM_STYLECHANGED value.</summary>
    WM_STYLECHANGED = 125,

    /// <summary>The WM_DISPLAYCHANGE value.</summary>
    WM_DISPLAYCHANGE = 126,

    /// <summary>The WM_GETICON value.</summary>
    WM_GETICON = 127,

    /// <summary>The WM_SETICON value.</summary>
    WM_SETICON = 128,

    /// <summary>The WM_NCCREATE value.</summary>
    WM_NCCREATE = 129,

    /// <summary>The WM_NCDESTROY value.</summary>
    WM_NCDESTROY = 130,

    /// <summary>The WM_NCCALCSIZE value.</summary>
    WM_NCCALCSIZE = 131,

    /// <summary>The WM_NCHITTEST value.</summary>
    WM_NCHITTEST = 132,

    /// <summary>The WM_NCPAINT value.</summary>
    WM_NCPAINT = 133,

    /// <summary>The WM_NCACTIVATE value.</summary>
    WM_NCACTIVATE = 134,

    /// <summary>The WM_GETDLGCODE value.</summary>
    WM_GETDLGCODE = 135,

    /// <summary>The WM_SYNCPAINT value.</summary>
    WM_SYNCPAINT = 136,

    /// <summary>The WM_SYNCTASK value.</summary>
    WM_SYNCTASK = 137,

    /// <summary>The WM_KLUDGEMINRECT value.</summary>
    WM_KLUDGEMINRECT = 139,

    /// <summary>The WM_LPKDRAWSWITCHWND value.</summary>
    WM_LPKDRAWSWITCHWND = 140,

    /// <summary>The WM_UAHDESTROYWINDOW value.</summary>
    WM_UAHDESTROYWINDOW = 144,

    /// <summary>The WM_UAHDRAWMENU value.</summary>
    WM_UAHDRAWMENU = 145,

    /// <summary>The WM_UAHDRAWMENUITEM value.</summary>
    WM_UAHDRAWMENUITEM = 146,

    /// <summary>The WM_UAHINITMENU value.</summary>
    WM_UAHINITMENU = 147,

    /// <summary>The WM_UAHMEASUREMENUITEM value.</summary>
    WM_UAHMEASUREMENUITEM = 148,

    /// <summary>The WM_UAHNCPAINTMENUPOPUP value.</summary>
    WM_UAHNCPAINTMENUPOPUP = 149,

    /// <summary>The WM_UAHUPDATE value.</summary>
    WM_UAHUPDATE = 150,

    /// <summary>The WM_NCMOUSEMOVE value.</summary>
    WM_NCMOUSEMOVE = 160,

    /// <summary>The WM_NCLBUTTONDOWN value.</summary>
    WM_NCLBUTTONDOWN = 161,

    /// <summary>The WM_NCLBUTTONUP value.</summary>
    WM_NCLBUTTONUP = 162,

    /// <summary>The WM_NCLBUTTONDBLCLK value.</summary>
    WM_NCLBUTTONDBLCLK = 163,

    /// <summary>The WM_NCRBUTTONDOWN value.</summary>
    WM_NCRBUTTONDOWN = 164,

    /// <summary>The WM_NCRBUTTONUP value.</summary>
    WM_NCRBUTTONUP = 165,

    /// <summary>The WM_NCRBUTTONDBLCLK value.</summary>
    WM_NCRBUTTONDBLCLK = 166,

    /// <summary>The WM_NCMBUTTONDOWN value.</summary>
    WM_NCMBUTTONDOWN = 167,

    /// <summary>The WM_NCMBUTTONUP value.</summary>
    WM_NCMBUTTONUP = 168,

    /// <summary>The WM_NCMBUTTONDBLCLK value.</summary>
    WM_NCMBUTTONDBLCLK = 169,

    /// <summary>The WM_NCXBUTTONDOWN value.</summary>
    WM_NCXBUTTONDOWN = 171,

    /// <summary>The WM_NCXBUTTONUP value.</summary>
    WM_NCXBUTTONUP = 172,

    /// <summary>The WM_NCXBUTTONDBLCLK value.</summary>
    WM_NCXBUTTONDBLCLK = 173,

    /// <summary>The WM_NCUAHDRAWCAPTION value.</summary>
    WM_NCUAHDRAWCAPTION = 174,

    /// <summary>The WM_NCUAHDRAWFRAME value.</summary>
    WM_NCUAHDRAWFRAME = 175,

    /// <summary>The EM_GETSEL value.</summary>
    EM_GETSEL = 176,

    /// <summary>The EM_SETSEL value.</summary>
    EM_SETSEL = 177,

    /// <summary>The EM_GETRECT value.</summary>
    EM_GETRECT = 178,

    /// <summary>The EM_SETRECT value.</summary>
    EM_SETRECT = 179,

    /// <summary>The EM_SETRECTNP value.</summary>
    EM_SETRECTNP = 180,

    /// <summary>The EM_SCROLL value.</summary>
    EM_SCROLL = 181,

    /// <summary>The EM_LINESCROLL value.</summary>
    EM_LINESCROLL = 182,

    /// <summary>The EM_SCROLLCARET value.</summary>
    EM_SCROLLCARET = 183,

    /// <summary>The EM_GETMODIFY value.</summary>
    EM_GETMODIFY = 184,

    /// <summary>The EM_SETMODIFY value.</summary>
    EM_SETMODIFY = 185,

    /// <summary>The EM_GETLINECOUNT value.</summary>
    EM_GETLINECOUNT = 186,

    /// <summary>The EM_LINEINDEX value.</summary>
    EM_LINEINDEX = 187,

    /// <summary>The EM_SETHANDLE value.</summary>
    EM_SETHANDLE = 188,

    /// <summary>The EM_GETHANDLE value.</summary>
    EM_GETHANDLE = 189,

    /// <summary>The EM_GETTHUMB value.</summary>
    EM_GETTHUMB = 190,

    /// <summary>The EM_LINELENGTH value.</summary>
    EM_LINELENGTH = 193,

    /// <summary>The EM_REPLACESEL value.</summary>
    EM_REPLACESEL = 194,

    /// <summary>The EM_SETFONT value.</summary>
    EM_SETFONT = 195,

    /// <summary>The EM_GETLINE value.</summary>
    EM_GETLINE = 196,

    /// <summary>The EM_LIMITTEXT value.</summary>
    EM_LIMITTEXT = 197,

    /// <summary>The EM_CANUNDO value.</summary>
    EM_CANUNDO = 198,

    /// <summary>The EM_UNDO value.</summary>
    EM_UNDO = 199,

    /// <summary>The EM_FMTLINES value.</summary>
    EM_FMTLINES = 200,

    /// <summary>The EM_LINEFROMCHAR value.</summary>
    EM_LINEFROMCHAR = 201,

    /// <summary>The EM_SETWORDBREAK value.</summary>
    EM_SETWORDBREAK = 202,

    /// <summary>The EM_SETTABSTOPS value.</summary>
    EM_SETTABSTOPS = 203,

    /// <summary>The EM_SETPASSWORDCHAR value.</summary>
    EM_SETPASSWORDCHAR = 204,

    /// <summary>The EM_EMPTYUNDOBUFFER value.</summary>
    EM_EMPTYUNDOBUFFER = 205,

    /// <summary>The EM_GETFIRSTVISIBLELINE value.</summary>
    EM_GETFIRSTVISIBLELINE = 206,

    /// <summary>The EM_SETREADONLY value.</summary>
    EM_SETREADONLY = 207,

    /// <summary>The EM_SETWORDBREAKPROC value.</summary>
    EM_SETWORDBREAKPROC = 208,

    /// <summary>The EM_GETWORDBREAKPROC value.</summary>
    EM_GETWORDBREAKPROC = 209,

    /// <summary>The EM_GETPASSWORDCHAR value.</summary>
    EM_GETPASSWORDCHAR = 210,

    /// <summary>The EM_SETMARGINS value.</summary>
    EM_SETMARGINS = 211,

    /// <summary>The EM_GETMARGINS value.</summary>
    EM_GETMARGINS = 212,

    /// <summary>The EM_GETLIMITTEXT value.</summary>
    EM_GETLIMITTEXT = 213,

    /// <summary>The EM_POSFROMCHAR value.</summary>
    EM_POSFROMCHAR = 214,

    /// <summary>The EM_CHARFROMPOS value.</summary>
    EM_CHARFROMPOS = 215,

    /// <summary>The EM_SETIMESTATUS value.</summary>
    EM_SETIMESTATUS = 216,

    /// <summary>The EM_GETIMESTATUS value.</summary>
    EM_GETIMESTATUS = 217,

    /// <summary>The EM_MSGMAX value.</summary>
    EM_MSGMAX = 218,

    /// <summary>The WM_INPUT_DEVICE_CHANGE value.</summary>
    WM_INPUT_DEVICE_CHANGE = 254,

    /// <summary>The WM_INPUT value.</summary>
    WM_INPUT = 255,

    /// <summary>The WM_KEYDOWN value.</summary>
    WM_KEYDOWN = 256,

    /// <summary>The WM_KEYUP value.</summary>
    WM_KEYUP = 257,

    /// <summary>The WM_CHAR value.</summary>
    WM_CHAR = 258,

    /// <summary>The WM_DEADCHAR value.</summary>
    WM_DEADCHAR = 259,

    /// <summary>The WM_SYSKEYDOWN value.</summary>
    WM_SYSKEYDOWN = 260,

    /// <summary>The WM_SYSKEYUP value.</summary>
    WM_SYSKEYUP = 261,

    /// <summary>The WM_SYSCHAR value.</summary>
    WM_SYSCHAR = 262,

    /// <summary>The WM_SYSDEADCHAR value.</summary>
    WM_SYSDEADCHAR = 263,

    /// <summary>The WM_UNICHAR value.</summary>
    WM_UNICHAR = 265,

    /// <summary>The WM_IME_STARTCOMPOSITION value.</summary>
    WM_IME_STARTCOMPOSITION = 269,

    /// <summary>The WM_IME_ENDCOMPOSITION value.</summary>
    WM_IME_ENDCOMPOSITION = 270,

    /// <summary>The WM_IME_COMPOSITION value.</summary>
    WM_IME_COMPOSITION = 271,

    /// <summary>The WM_INITDIALOG value.</summary>
    WM_INITDIALOG = 272,

    /// <summary>The WM_COMMAND value.</summary>
    WM_COMMAND = 273,

    /// <summary>The WM_SYSCOMMAND value.</summary>
    WM_SYSCOMMAND = 274,

    /// <summary>The WM_TIMER value.</summary>
    WM_TIMER = 275,

    /// <summary>The WM_HSCROLL value.</summary>
    WM_HSCROLL = 276,

    /// <summary>The WM_VSCROLL value.</summary>
    WM_VSCROLL = 277,

    /// <summary>The WM_INITMENU value.</summary>
    WM_INITMENU = 278,

    /// <summary>The WM_INITMENUPOPUP value.</summary>
    WM_INITMENUPOPUP = 279,

    /// <summary>The WM_GESTURE value.</summary>
    WM_GESTURE = 281,

    /// <summary>The WM_GESTURENOTIFY value.</summary>
    WM_GESTURENOTIFY = 282,

    /// <summary>The WM_MENUSELECT value.</summary>
    WM_MENUSELECT = 287,

    /// <summary>The WM_MENUCHAR value.</summary>
    WM_MENUCHAR = 288,

    /// <summary>The WM_ENTERIDLE value.</summary>
    WM_ENTERIDLE = 289,

    /// <summary>The WM_MENURBUTTONUP value.</summary>
    WM_MENURBUTTONUP = 290,

    /// <summary>The WM_MENUDRAG value.</summary>
    WM_MENUDRAG = 291,

    /// <summary>The WM_MENUGETOBJECT value.</summary>
    WM_MENUGETOBJECT = 292,

    /// <summary>The WM_UNINITMENUPOPUP value.</summary>
    WM_UNINITMENUPOPUP = 293,

    /// <summary>The WM_MENUCOMMAND value.</summary>
    WM_MENUCOMMAND = 294,

    /// <summary>The WM_CHANGEUISTATE value.</summary>
    WM_CHANGEUISTATE = 295,

    /// <summary>The WM_UPDATEUISTATE value.</summary>
    WM_UPDATEUISTATE = 296,

    /// <summary>The WM_QUERYUISTATE value.</summary>
    WM_QUERYUISTATE = 297,

    /// <summary>The WM_CTLCOLORMSGBOX value.</summary>
    WM_CTLCOLORMSGBOX = 306,

    /// <summary>The WM_CTLCOLOREDIT value.</summary>
    WM_CTLCOLOREDIT = 307,

    /// <summary>The WM_CTLCOLORLISTBOX value.</summary>
    WM_CTLCOLORLISTBOX = 308,

    /// <summary>The WM_CTLCOLORBTN value.</summary>
    WM_CTLCOLORBTN = 309,

    /// <summary>The WM_CTLCOLORDLG value.</summary>
    WM_CTLCOLORDLG = 310,

    /// <summary>The WM_CTLCOLORSCROLLBAR value.</summary>
    WM_CTLCOLORSCROLLBAR = 311,

    /// <summary>The WM_CTLCOLORSTATIC value.</summary>
    WM_CTLCOLORSTATIC = 312,

    /// <summary>The CB_GETEDITSEL value.</summary>
    CB_GETEDITSEL = 320,

    /// <summary>The CB_LIMITTEXT value.</summary>
    CB_LIMITTEXT = 321,

    /// <summary>The CB_SETEDITSEL value.</summary>
    CB_SETEDITSEL = 322,

    /// <summary>The CB_ADDSTRING value.</summary>
    CB_ADDSTRING = 323,

    /// <summary>The CB_DELETESTRING value.</summary>
    CB_DELETESTRING = 324,

    /// <summary>The CB_DIR value.</summary>
    CB_DIR = 325,

    /// <summary>The CB_GETCOUNT value.</summary>
    CB_GETCOUNT = 326,

    /// <summary>The CB_GETCURSEL value.</summary>
    CB_GETCURSEL = 327,

    /// <summary>The CB_GETLBTEXT value.</summary>
    CB_GETLBTEXT = 328,

    /// <summary>The CB_GETLBTEXTLEN value.</summary>
    CB_GETLBTEXTLEN = 329,

    /// <summary>The CB_INSERTSTRING value.</summary>
    CB_INSERTSTRING = 330,

    /// <summary>The CB_RESETCONTENT value.</summary>
    CB_RESETCONTENT = 331,

    /// <summary>The CB_FINDSTRING value.</summary>
    CB_FINDSTRING = 332,

    /// <summary>The CB_SELECTSTRING value.</summary>
    CB_SELECTSTRING = 333,

    /// <summary>The CB_SETCURSEL value.</summary>
    CB_SETCURSEL = 334,

    /// <summary>The CB_SHOWDROPDOWN value.</summary>
    CB_SHOWDROPDOWN = 335,

    /// <summary>The CB_GETITEMDATA value.</summary>
    CB_GETITEMDATA = 336,

    /// <summary>The CB_SETITEMDATA value.</summary>
    CB_SETITEMDATA = 337,

    /// <summary>The CB_GETDROPPEDCONTROLRECT value.</summary>
    CB_GETDROPPEDCONTROLRECT = 338,

    /// <summary>The CB_SETITEMHEIGHT value.</summary>
    CB_SETITEMHEIGHT = 339,

    /// <summary>The CB_GETITEMHEIGHT value.</summary>
    CB_GETITEMHEIGHT = 340,

    /// <summary>The CB_SETEXTENDEDUI value.</summary>
    CB_SETEXTENDEDUI = 341,

    /// <summary>The CB_GETEXTENDEDUI value.</summary>
    CB_GETEXTENDEDUI = 342,

    /// <summary>The CB_GETDROPPEDSTATE value.</summary>
    CB_GETDROPPEDSTATE = 343,

    /// <summary>The CB_FINDSTRINGEXACT value.</summary>
    CB_FINDSTRINGEXACT = 344,

    /// <summary>The CB_SETLOCALE value.</summary>
    CB_SETLOCALE = 345,

    /// <summary>The CB_GETLOCALE value.</summary>
    CB_GETLOCALE = 346,

    /// <summary>The CB_GETTOPINDEX value.</summary>
    CB_GETTOPINDEX = 347,

    /// <summary>The CB_SETTOPINDEX value.</summary>
    CB_SETTOPINDEX = 348,

    /// <summary>The CB_GETHORIZONTALEXTENT value.</summary>
    CB_GETHORIZONTALEXTENT = 349,

    /// <summary>The CB_SETHORIZONTALEXTENT value.</summary>
    CB_SETHORIZONTALEXTENT = 350,

    /// <summary>The CB_GETDROPPEDWIDTH value.</summary>
    CB_GETDROPPEDWIDTH = 351,

    /// <summary>The CB_SETDROPPEDWIDTH value.</summary>
    CB_SETDROPPEDWIDTH = 352,

    /// <summary>The CB_INITSTORAGE value.</summary>
    CB_INITSTORAGE = 353,

    /// <summary>The CB_MSGMAX_OLD value.</summary>
    CB_MSGMAX_OLD = 354,

    /// <summary>The CB_MULTIPLEADDSTRING value.</summary>
    CB_MULTIPLEADDSTRING = 355,

    /// <summary>The CB_GETCOMBOBOXINFO value.</summary>
    CB_GETCOMBOBOXINFO = 356,

    /// <summary>The CB_MSGMAX value.</summary>
    CB_MSGMAX = 357,

    /// <summary>The LB_ADDSTRING value.</summary>
    LB_ADDSTRING = 384,

    /// <summary>The LB_INSERTSTRING value.</summary>
    LB_INSERTSTRING = 385,

    /// <summary>The LB_DELETESTRING value.</summary>
    LB_DELETESTRING = 386,

    /// <summary>The LB_SELITEMRANGEEX value.</summary>
    LB_SELITEMRANGEEX = 387,

    /// <summary>The LB_RESETCONTENT value.</summary>
    LB_RESETCONTENT = 388,

    /// <summary>The LB_SETSEL value.</summary>
    LB_SETSEL = 389,

    /// <summary>The LB_SETCURSEL value.</summary>
    LB_SETCURSEL = 390,

    /// <summary>The LB_GETSEL value.</summary>
    LB_GETSEL = 391,

    /// <summary>The LB_GETCURSEL value.</summary>
    LB_GETCURSEL = 392,

    /// <summary>The LB_GETTEXT value.</summary>
    LB_GETTEXT = 393,

    /// <summary>The LB_GETTEXTLEN value.</summary>
    LB_GETTEXTLEN = 394,

    /// <summary>The LB_GETCOUNT value.</summary>
    LB_GETCOUNT = 395,

    /// <summary>The LB_SELECTSTRING value.</summary>
    LB_SELECTSTRING = 396,

    /// <summary>The LB_DIR value.</summary>
    LB_DIR = 397,

    /// <summary>The LB_GETTOPINDEX value.</summary>
    LB_GETTOPINDEX = 398,

    /// <summary>The LB_FINDSTRING value.</summary>
    LB_FINDSTRING = 399,

    /// <summary>The LB_GETSELCOUNT value.</summary>
    LB_GETSELCOUNT = 400,

    /// <summary>The LB_GETSELITEMS value.</summary>
    LB_GETSELITEMS = 401,

    /// <summary>The LB_SETTABSTOPS value.</summary>
    LB_SETTABSTOPS = 402,

    /// <summary>The LB_GETHORIZONTALEXTENT value.</summary>
    LB_GETHORIZONTALEXTENT = 403,

    /// <summary>The LB_SETHORIZONTALEXTENT value.</summary>
    LB_SETHORIZONTALEXTENT = 404,

    /// <summary>The LB_SETCOLUMNWIDTH value.</summary>
    LB_SETCOLUMNWIDTH = 405,

    /// <summary>The LB_ADDFILE value.</summary>
    LB_ADDFILE = 406,

    /// <summary>The LB_SETTOPINDEX value.</summary>
    LB_SETTOPINDEX = 407,

    /// <summary>The LB_GETITEMRECT value.</summary>
    LB_GETITEMRECT = 408,

    /// <summary>The LB_GETITEMDATA value.</summary>
    LB_GETITEMDATA = 409,

    /// <summary>The LB_SETITEMDATA value.</summary>
    LB_SETITEMDATA = 410,

    /// <summary>The LB_SELITEMRANGE value.</summary>
    LB_SELITEMRANGE = 411,

    /// <summary>The LB_SETANCHORINDEX value.</summary>
    LB_SETANCHORINDEX = 412,

    /// <summary>The LB_GETANCHORINDEX value.</summary>
    LB_GETANCHORINDEX = 413,

    /// <summary>The LB_SETCARETINDEX value.</summary>
    LB_SETCARETINDEX = 414,

    /// <summary>The LB_GETCARETINDEX value.</summary>
    LB_GETCARETINDEX = 415,

    /// <summary>The LB_SETITEMHEIGHT value.</summary>
    LB_SETITEMHEIGHT = 416,

    /// <summary>The LB_GETITEMHEIGHT value.</summary>
    LB_GETITEMHEIGHT = 417,

    /// <summary>The LB_FINDSTRINGEXACT value.</summary>
    LB_FINDSTRINGEXACT = 418,

    /// <summary>The LBCB_CARETON value.</summary>
    LBCB_CARETON = 419,

    /// <summary>The LBCB_CARETOFF value.</summary>
    LBCB_CARETOFF = 420,

    /// <summary>The LB_SETLOCALE value.</summary>
    LB_SETLOCALE = 421,

    /// <summary>The LB_GETLOCALE value.</summary>
    LB_GETLOCALE = 422,

    /// <summary>The LB_SETCOUNT value.</summary>
    LB_SETCOUNT = 423,

    /// <summary>The LB_INITSTORAGE value.</summary>
    LB_INITSTORAGE = 424,

    /// <summary>The LB_ITEMFROMPOINT value.</summary>
    LB_ITEMFROMPOINT = 425,

    /// <summary>The LB_INSERTSTRINGUPPER value.</summary>
    LB_INSERTSTRINGUPPER = 426,

    /// <summary>The LB_INSERTSTRINGLOWER value.</summary>
    LB_INSERTSTRINGLOWER = 427,

    /// <summary>The LB_ADDSTRINGUPPER value.</summary>
    LB_ADDSTRINGUPPER = 428,

    /// <summary>The LB_ADDSTRINGLOWER value.</summary>
    LB_ADDSTRINGLOWER = 429,

    /// <summary>The LBCB_STARTTRACK value.</summary>
    LBCB_STARTTRACK = 430,

    /// <summary>The LBCB_ENDTRACK value.</summary>
    LBCB_ENDTRACK = 431,

    /// <summary>The LB_MSGMAX_OLD value.</summary>
    LB_MSGMAX_OLD = 432,

    /// <summary>The LB_MULTIPLEADDSTRING value.</summary>
    LB_MULTIPLEADDSTRING = 433,

    /// <summary>The LB_GETLISTBOXINFO value.</summary>
    LB_GETLISTBOXINFO = 434,

    /// <summary>The LB_MSGMAX value.</summary>
    LB_MSGMAX = 435,

    /// <summary>The MN_FIRST value.</summary>
    MN_FIRST = 480,

    /// <summary>The WM_GETHMENU value.</summary>
    WM_GETHMENU = 481,

    /// <summary>The WM_MOUSEMOVE value.</summary>
    WM_MOUSEMOVE = 512,

    /// <summary>The WM_LBUTTONDOWN value.</summary>
    WM_LBUTTONDOWN = 513,

    /// <summary>The WM_LBUTTONUP value.</summary>
    WM_LBUTTONUP = 514,

    /// <summary>The WM_LBUTTONDBLCLK value.</summary>
    WM_LBUTTONDBLCLK = 515,

    /// <summary>The WM_RBUTTONDOWN value.</summary>
    WM_RBUTTONDOWN = 516,

    /// <summary>The WM_RBUTTONUP value.</summary>
    WM_RBUTTONUP = 517,

    /// <summary>The WM_RBUTTONDBLCLK value.</summary>
    WM_RBUTTONDBLCLK = 518,

    /// <summary>The WM_MBUTTONDOWN value.</summary>
    WM_MBUTTONDOWN = 519,

    /// <summary>The WM_MBUTTONUP value.</summary>
    WM_MBUTTONUP = 520,

    /// <summary>The WM_MBUTTONDBLCLK value.</summary>
    WM_MBUTTONDBLCLK = 521,

    /// <summary>The WM_MOUSEWHEEL value.</summary>
    WM_MOUSEWHEEL = 522,

    /// <summary>The WM_XBUTTONDOWN value.</summary>
    WM_XBUTTONDOWN = 523,

    /// <summary>The WM_XBUTTONUP value.</summary>
    WM_XBUTTONUP = 524,

    /// <summary>The WM_XBUTTONDBLCLK value.</summary>
    WM_XBUTTONDBLCLK = 525,

    /// <summary>The WM_MOUSEHWHEEL value.</summary>
    WM_MOUSEHWHEEL = 526,

    /// <summary>The WM_PARENTNOTIFY value.</summary>
    WM_PARENTNOTIFY = 528,

    /// <summary>The WM_ENTERMENULOOP value.</summary>
    WM_ENTERMENULOOP = 529,

    /// <summary>The WM_EXITMENULOOP value.</summary>
    WM_EXITMENULOOP = 530,

    /// <summary>The WM_NEXTMENU value.</summary>
    WM_NEXTMENU = 531,

    /// <summary>The WM_SIZING value.</summary>
    WM_SIZING = 532,

    /// <summary>The WM_CAPTURECHANGED value.</summary>
    WM_CAPTURECHANGED = 533,

    /// <summary>The WM_MOVING value.</summary>
    WM_MOVING = 534,

    /// <summary>The WM_POWERBROADCAST value.</summary>
    WM_POWERBROADCAST = 536,

    /// <summary>The WM_DEVICECHANGE value.</summary>
    WM_DEVICECHANGE = 537,

    /// <summary>The WM_MDICREATE value.</summary>
    WM_MDICREATE = 544,

    /// <summary>The WM_MDIDESTROY value.</summary>
    WM_MDIDESTROY = 545,

    /// <summary>The WM_MDIACTIVATE value.</summary>
    WM_MDIACTIVATE = 546,

    /// <summary>The WM_MDIRESTORE value.</summary>
    WM_MDIRESTORE = 547,

    /// <summary>The WM_MDINEXT value.</summary>
    WM_MDINEXT = 548,

    /// <summary>The WM_MDIMAXIMIZE value.</summary>
    WM_MDIMAXIMIZE = 549,

    /// <summary>The WM_MDITILE value.</summary>
    WM_MDITILE = 550,

    /// <summary>The WM_MDICASCADE value.</summary>
    WM_MDICASCADE = 551,

    /// <summary>The WM_MDIICONARRANGE value.</summary>
    WM_MDIICONARRANGE = 552,

    /// <summary>The WM_MDIGETACTIVE value.</summary>
    WM_MDIGETACTIVE = 553,

    /// <summary>The WM_MDISETMENU value.</summary>
    WM_MDISETMENU = 560,

    /// <summary>The WM_ENTERSIZEMOVE value.</summary>
    WM_ENTERSIZEMOVE = 561,

    /// <summary>The WM_EXITSIZEMOVE value.</summary>
    WM_EXITSIZEMOVE = 562,

    /// <summary>The WM_DROPFILES value.</summary>
    WM_DROPFILES = 563,

    /// <summary>The WM_MDIREFRESHMENU value.</summary>
    WM_MDIREFRESHMENU = 564,

    /// <summary>The WM_POINTERDEVICECHANGE value.</summary>
    WM_POINTERDEVICECHANGE = 568,

    /// <summary>The WM_POINTERDEVICEINRANGE value.</summary>
    WM_POINTERDEVICEINRANGE = 569,

    /// <summary>The WM_POINTERDEVICEOUTOFRANGE value.</summary>
    WM_POINTERDEVICEOUTOFRANGE = 570,

    /// <summary>The WM_TOUCH value.</summary>
    WM_TOUCH = 576,

    /// <summary>The WM_NCPOINTERUPDATE value.</summary>
    WM_NCPOINTERUPDATE = 577,

    /// <summary>The WM_NCPOINTERDOWN value.</summary>
    WM_NCPOINTERDOWN = 578,

    /// <summary>The WM_NCPOINTERUP value.</summary>
    WM_NCPOINTERUP = 579,

    /// <summary>The WM_POINTERUPDATE value.</summary>
    WM_POINTERUPDATE = 581,

    /// <summary>The WM_POINTERDOWN value.</summary>
    WM_POINTERDOWN = 582,

    /// <summary>The WM_POINTERUP value.</summary>
    WM_POINTERUP = 583,

    /// <summary>The WM_POINTERENTER value.</summary>
    WM_POINTERENTER = 585,

    /// <summary>The WM_POINTERLEAVE value.</summary>
    WM_POINTERLEAVE = 586,

    /// <summary>The WM_POINTERACTIVATE value.</summary>
    WM_POINTERACTIVATE = 587,

    /// <summary>The WM_POINTERCAPTURECHANGED value.</summary>
    WM_POINTERCAPTURECHANGED = 588,

    /// <summary>The WM_TOUCHHITTESTING value.</summary>
    WM_TOUCHHITTESTING = 589,

    /// <summary>The WM_POINTERWHEEL value.</summary>
    WM_POINTERWHEEL = 590,

    /// <summary>The WM_POINTERHWHEEL value.</summary>
    WM_POINTERHWHEEL = 591,

    /// <summary>The DM_POINTERHITTEST value.</summary>
    DM_POINTERHITTEST = 592,

    /// <summary>The WM_POINTERROUTEDTO value.</summary>
    WM_POINTERROUTEDTO = 593,

    /// <summary>The WM_POINTERROUTEDAWAY value.</summary>
    WM_POINTERROUTEDAWAY = 594,

    /// <summary>The WM_POINTERROUTEDRELEASED value.</summary>
    WM_POINTERROUTEDRELEASED = 595,

    /// <summary>The WM_IME_REPORT value.</summary>
    WM_IME_REPORT = 640,

    /// <summary>The WM_IME_SETCONTEXT value.</summary>
    WM_IME_SETCONTEXT = 641,

    /// <summary>The WM_IME_NOTIFY value.</summary>
    WM_IME_NOTIFY = 642,

    /// <summary>The WM_IME_CONTROL value.</summary>
    WM_IME_CONTROL = 643,

    /// <summary>The WM_IME_COMPOSITIONFULL value.</summary>
    WM_IME_COMPOSITIONFULL = 644,

    /// <summary>The WM_IME_SELECT value.</summary>
    WM_IME_SELECT = 645,

    /// <summary>The WM_IME_CHAR value.</summary>
    WM_IME_CHAR = 646,

    /// <summary>The WM_IME_REQUEST value.</summary>
    WM_IME_REQUEST = 648,

    /// <summary>The WM_IME_KEYDOWN value.</summary>
    WM_IME_KEYDOWN = 656,

    /// <summary>The WM_IME_KEYUP value.</summary>
    WM_IME_KEYUP = 657,

    /// <summary>The WM_NCMOUSEHOVER value.</summary>
    WM_NCMOUSEHOVER = 672,

    /// <summary>The WM_MOUSEHOVER value.</summary>
    WM_MOUSEHOVER = 673,

    /// <summary>The WM_NCMOUSELEAVE value.</summary>
    WM_NCMOUSELEAVE = 674,

    /// <summary>The WM_MOUSELEAVE value.</summary>
    WM_MOUSELEAVE = 675,

    /// <summary>The WM_WTSSESSION_CHANGE value.</summary>
    WM_WTSSESSION_CHANGE = 689,

    /// <summary>The WM_TABLET_FIRST value.</summary>
    WM_TABLET_FIRST = 704,

    /// <summary>The WM_POINTERDEVICEADDED value.</summary>
    WM_POINTERDEVICEADDED = 712,

    /// <summary>The WM_POINTERDEVICEDELETED value.</summary>
    WM_POINTERDEVICEDELETED = 713,

    /// <summary>The WM_FLICK value.</summary>
    WM_FLICK = 715,

    /// <summary>The WM_FLICKINTERNAL value.</summary>
    WM_FLICKINTERNAL = 717,

    /// <summary>The WM_BRIGHTNESSCHANGED value.</summary>
    WM_BRIGHTNESSCHANGED = 718,

    /// <summary>The WM_TABLET_LAST value.</summary>
    WM_TABLET_LAST = 735,

    /// <summary>The WM_DPICHANGED value.</summary>
    WM_DPICHANGED = 736,

    /// <summary>The WM_DPICHANGED_BEFOREPARENT value.</summary>
    WM_DPICHANGED_BEFOREPARENT = 738,

    /// <summary>The WM_DPICHANGED_AFTERPARENT value.</summary>
    WM_DPICHANGED_AFTERPARENT = 739,

    /// <summary>The WM_GETDPISCALEDSIZE value.</summary>
    WM_GETDPISCALEDSIZE = 740,

    /// <summary>The WM_CUT value.</summary>
    WM_CUT = 768,

    /// <summary>The WM_COPY value.</summary>
    WM_COPY = 769,

    /// <summary>The WM_PASTE value.</summary>
    WM_PASTE = 770,

    /// <summary>The WM_CLEAR value.</summary>
    WM_CLEAR = 771,

    /// <summary>The WM_UNDO value.</summary>
    WM_UNDO = 772,

    /// <summary>The WM_RENDERFORMAT value.</summary>
    WM_RENDERFORMAT = 773,

    /// <summary>The WM_RENDERALLFORMATS value.</summary>
    WM_RENDERALLFORMATS = 774,

    /// <summary>The WM_DESTROYCLIPBOARD value.</summary>
    WM_DESTROYCLIPBOARD = 775,

    /// <summary>The WM_DRAWCLIPBOARD value.</summary>
    WM_DRAWCLIPBOARD = 776,

    /// <summary>The WM_PAINTCLIPBOARD value.</summary>
    WM_PAINTCLIPBOARD = 777,

    /// <summary>The WM_VSCROLLCLIPBOARD value.</summary>
    WM_VSCROLLCLIPBOARD = 778,

    /// <summary>The WM_SIZECLIPBOARD value.</summary>
    WM_SIZECLIPBOARD = 779,

    /// <summary>The WM_ASKCBFORMATNAME value.</summary>
    WM_ASKCBFORMATNAME = 780,

    /// <summary>The WM_CHANGECBCHAIN value.</summary>
    WM_CHANGECBCHAIN = 781,

    /// <summary>The WM_HSCROLLCLIPBOARD value.</summary>
    WM_HSCROLLCLIPBOARD = 782,

    /// <summary>The WM_QUERYNEWPALETTE value.</summary>
    WM_QUERYNEWPALETTE = 783,

    /// <summary>The WM_PALETTEISCHANGING value.</summary>
    WM_PALETTEISCHANGING = 784,

    /// <summary>The WM_PALETTECHANGED value.</summary>
    WM_PALETTECHANGED = 785,

    /// <summary>The WM_HOTKEY value.</summary>
    WM_HOTKEY = 786,

    /// <summary>The WM_SYSMENU value.</summary>
    WM_SYSMENU = 787,

    /// <summary>The WM_HOOKMSG value.</summary>
    WM_HOOKMSG = 788,

    /// <summary>The WM_EXITPROCESS value.</summary>
    WM_EXITPROCESS = 789,

    /// <summary>The WM_WAKETHREAD value.</summary>
    WM_WAKETHREAD = 790,

    /// <summary>The WM_PRINT value.</summary>
    WM_PRINT = 791,

    /// <summary>The WM_PRINTCLIENT value.</summary>
    WM_PRINTCLIENT = 792,

    /// <summary>The WM_APPCOMMAND value.</summary>
    WM_APPCOMMAND = 793,

    /// <summary>The WM_THEMECHANGED value.</summary>
    WM_THEMECHANGED = 794,

    /// <summary>The WM_UAHINIT value.</summary>
    WM_UAHINIT = 795,

    /// <summary>The WM_DESKTOPNOTIFY value.</summary>
    WM_DESKTOPNOTIFY = 796,

    /// <summary>The WM_CLIPBOARDUPDATE value.</summary>
    WM_CLIPBOARDUPDATE = 797,

    /// <summary>The WM_DWMCOMPOSITIONCHANGED value.</summary>
    WM_DWMCOMPOSITIONCHANGED = 798,

    /// <summary>The WM_DWMNCRENDERINGCHANGED value.</summary>
    WM_DWMNCRENDERINGCHANGED = 799,

    /// <summary>The WM_DWMCOLORIZATIONCOLORCHANGED value.</summary>
    WM_DWMCOLORIZATIONCOLORCHANGED = 800,

    /// <summary>The WM_DWMWINDOWMAXIMIZEDCHANGE value.</summary>
    WM_DWMWINDOWMAXIMIZEDCHANGE = 801,

    /// <summary>The WM_DWMEXILEFRAME value.</summary>
    WM_DWMEXILEFRAME = 802,

    /// <summary>The WM_DWMSENDICONICTHUMBNAIL value.</summary>
    WM_DWMSENDICONICTHUMBNAIL = 803,

    /// <summary>The WM_MAGNIFICATION_STARTED value.</summary>
    WM_MAGNIFICATION_STARTED = 804,

    /// <summary>The WM_MAGNIFICATION_ENDED value.</summary>
    WM_MAGNIFICATION_ENDED = 805,

    /// <summary>The WM_DWMSENDICONICLIVEPREVIEWBITMAP value.</summary>
    WM_DWMSENDICONICLIVEPREVIEWBITMAP = 806,

    /// <summary>The WM_DWMTHUMBNAILSIZECHANGED value.</summary>
    WM_DWMTHUMBNAILSIZECHANGED = 807,

    /// <summary>The WM_MAGNIFICATION_OUTPUT value.</summary>
    WM_MAGNIFICATION_OUTPUT = 808,

    /// <summary>The WM_BSDRDATA value.</summary>
    WM_BSDRDATA = 809,

    /// <summary>The WM_DWMTRANSITIONSTATECHANGED value.</summary>
    WM_DWMTRANSITIONSTATECHANGED = 810,

    /// <summary>The WM_KEYBOARDCORRECTIONCALLOUT value.</summary>
    WM_KEYBOARDCORRECTIONCALLOUT = 812,

    /// <summary>The WM_KEYBOARDCORRECTIONACTION value.</summary>
    WM_KEYBOARDCORRECTIONACTION = 813,

    /// <summary>The WM_UIACTION value.</summary>
    WM_UIACTION = 814,

    /// <summary>The WM_ROUTED_UI_EVENT value.</summary>
    WM_ROUTED_UI_EVENT = 815,

    /// <summary>The WM_MEASURECONTROL value.</summary>
    WM_MEASURECONTROL = 816,

    /// <summary>The WM_GETACTIONTEXT value.</summary>
    WM_GETACTIONTEXT = 817,

    /// <summary>The WM_FORWARDKEYDOWN value.</summary>
    WM_FORWARDKEYDOWN = 819,

    /// <summary>The WM_FORWARDKEYUP value.</summary>
    WM_FORWARDKEYUP = 820,

    /// <summary>The WM_GETTITLEBARINFOEX value.</summary>
    WM_GETTITLEBARINFOEX = 831,

    /// <summary>The WM_NOTIFYWOW value.</summary>
    WM_NOTIFYWOW = 832,

    /// <summary>The WM_HANDHELDFIRST value.</summary>
    WM_HANDHELDFIRST = 856,

    /// <summary>The WM_HANDHELDLAST value.</summary>
    WM_HANDHELDLAST = 863,

    /// <summary>The WM_AFXFIRST value.</summary>
    WM_AFXFIRST = 864,

    /// <summary>The WM_AFXLAST value.</summary>
    WM_AFXLAST = 895,

    /// <summary>The WM_PENWINFIRST value.</summary>
    WM_PENWINFIRST = 896,

    /// <summary>The WM_PENWINLAST value.</summary>
    WM_PENWINLAST = 911,

    /// <summary>The MM_JOY1MOVE value.</summary>
    MM_JOY1MOVE = 928,

    /// <summary>The MM_JOY2MOVE value.</summary>
    MM_JOY2MOVE = 929,

    /// <summary>The MM_JOY1ZMOVE value.</summary>
    MM_JOY1ZMOVE = 930,

    /// <summary>The MM_JOY2ZMOVE value.</summary>
    MM_JOY2ZMOVE = 931,

    /// <summary>The MM_JOY1BUTTONDOWN value.</summary>
    MM_JOY1BUTTONDOWN = 949,

    /// <summary>The MM_JOY2BUTTONDOWN value.</summary>
    MM_JOY2BUTTONDOWN = 950,

    /// <summary>The MM_JOY1BUTTONUP value.</summary>
    MM_JOY1BUTTONUP = 951,

    /// <summary>The MM_JOY2BUTTONUP value.</summary>
    MM_JOY2BUTTONUP = 952,

    /// <summary>The MM_MCINOTIFY value.</summary>
    MM_MCINOTIFY = 953,

    /// <summary>The MM_WOM_OPEN value.</summary>
    MM_WOM_OPEN = 955,

    /// <summary>The MM_WOM_CLOSE value.</summary>
    MM_WOM_CLOSE = 956,

    /// <summary>The MM_WOM_DONE value.</summary>
    MM_WOM_DONE = 957,

    /// <summary>The MM_WIM_OPEN value.</summary>
    MM_WIM_OPEN = 958,

    /// <summary>The MM_WIM_CLOSE value.</summary>
    MM_WIM_CLOSE = 959,

    /// <summary>The MM_WIM_DATA value.</summary>
    MM_WIM_DATA = 960,

    /// <summary>The MM_MIM_OPEN value.</summary>
    MM_MIM_OPEN = 961,

    /// <summary>The MM_MIM_CLOSE value.</summary>
    MM_MIM_CLOSE = 962,

    /// <summary>The MM_MIM_DATA value.</summary>
    MM_MIM_DATA = 963,

    /// <summary>The MM_MIM_LONGDATA value.</summary>
    MM_MIM_LONGDATA = 964,

    /// <summary>The MM_MIM_ERROR value.</summary>
    MM_MIM_ERROR = 965,

    /// <summary>The MM_MIM_LONGERROR value.</summary>
    MM_MIM_LONGERROR = 966,

    /// <summary>The MM_MOM_OPEN value.</summary>
    MM_MOM_OPEN = 967,

    /// <summary>The MM_MOM_CLOSE value.</summary>
    MM_MOM_CLOSE = 968,

    /// <summary>The MM_MOM_DONE value.</summary>
    MM_MOM_DONE = 969,

    /// <summary>The MM_MOM_POSITIONCB value.</summary>
    MM_MOM_POSITIONCB = 970,

    /// <summary>The MM_MCISIGNAL value.</summary>
    MM_MCISIGNAL = 971,

    /// <summary>The MM_MIM_MOREDATA value.</summary>
    MM_MIM_MOREDATA = 972,

    /// <summary>The MM_DRVM_OPEN value.</summary>
    MM_DRVM_OPEN = 976,

    /// <summary>The MM_DRVM_CLOSE value.</summary>
    MM_DRVM_CLOSE = 977,

    /// <summary>The MM_DRVM_DATA value.</summary>
    MM_DRVM_DATA = 978,

    /// <summary>The MM_DRVM_ERROR value.</summary>
    MM_DRVM_ERROR = 979,

    /// <summary>The MM_STREAM_OPEN value.</summary>
    MM_STREAM_OPEN = 980,

    /// <summary>The MM_STREAM_CLOSE value.</summary>
    MM_STREAM_CLOSE = 981,

    /// <summary>The MM_STREAM_DONE value.</summary>
    MM_STREAM_DONE = 982,

    /// <summary>The MM_STREAM_ERROR value.</summary>
    MM_STREAM_ERROR = 983,

    /// <summary>The WM_USER value.</summary>
    WM_USER = 1024,

    /// <summary>The NIN_SELECT value.</summary>
    NIN_SELECT = WM_USER,

    /// <summary>The NIN_KEYSELECT value.</summary>
    NIN_KEYSELECT = 1025,

    /// <summary>The NIN_BALLOONSHOW value.</summary>
    NIN_BALLOONSHOW = 1026,

    /// <summary>The NIN_BALLOONHIDE value.</summary>
    NIN_BALLOONHIDE = 1027,

    /// <summary>The NIN_BALLOONTIMEOUT value.</summary>
    NIN_BALLOONTIMEOUT = 1028,

    /// <summary>The NIN_BALLOONUSERCLICK value.</summary>
    NIN_BALLOONUSERCLICK = 1029,

    /// <summary>The NIN_POPUPOPEN value.</summary>
    NIN_POPUPOPEN = 1030,

    /// <summary>The NIN_POPUPCLOSE value.</summary>
    NIN_POPUPCLOSE = 1031,

    /// <summary>The WM_REFLECT value.</summary>
    WM_REFLECT = 8192,

    /// <summary>The WM_APP value.</summary>
    WM_APP = 32_768,

    /// <summary>The WM_APPLICATION_STRING value.</summary>
    WM_APPLICATION_STRING = 49_152,

    /// <summary>The WM_RASDIALEVENT value.</summary>
    WM_RASDIALEVENT = 52_429,
}
