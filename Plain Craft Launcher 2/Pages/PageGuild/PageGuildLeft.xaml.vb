''' <summary>
''' 「玄剑」一级页的左栏：账号 / 玄剑姬 / 投影库。
''' </summary>
Public Class PageGuildLeft

    Private IsPageSwitched As Boolean = False

    ''' <summary>当前子页面编号。从 0 开始计算，与 PanItem 中的下标一致。</summary>
    Public PageID As FormMain.PageSubType = FormMain.PageSubType.GuildAccount

    Public Sub New()
        InitializeComponent()
        PageID = FormMain.PageSubType.GuildAccount
    End Sub

    Private Sub PageGuildLeft_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        If IsPageSwitched Then Return
        If ItemAccount.Checked OrElse ItemAsk.Checked OrElse ItemProjection.Checked Then Return
        ItemAccount.SetChecked(True, False, False)
    End Sub

    Private Sub PageGuildLeft_Unloaded(sender As Object, e As RoutedEventArgs) Handles Me.Unloaded
        IsPageSwitched = False
    End Sub

    ''' <summary>勾选事件改变页面。</summary>
    Private Sub PageCheck(sender As FrameworkElement, e As RouteEventArgs) Handles ItemAccount.Check, ItemAsk.Check, ItemProjection.Check
        '尚未初始化控件属性时 sender.Tag 为 Nothing；用 IsLoaded 会挡住模拟点击，因此不能用
        If sender.Tag IsNot Nothing Then PageChange(Val(sender.Tag))
    End Sub

    Public Function PageGet(Optional ID As FormMain.PageSubType = -1)
        If ID = -1 Then ID = PageID
        Select Case ID
            Case FormMain.PageSubType.GuildAccount
                If FrmGuildAccount Is Nothing Then FrmGuildAccount = New PageGuildAccount
                Return FrmGuildAccount
            Case FormMain.PageSubType.GuildAsk
                If FrmGuildAsk Is Nothing Then FrmGuildAsk = New PageGuildAsk
                Return FrmGuildAsk
            Case FormMain.PageSubType.GuildProjection
                If FrmGuildProjection Is Nothing Then FrmGuildProjection = New PageGuildProjection
                Return FrmGuildProjection
            Case Else
                Throw New Exception("未知的玄剑子页面种类：" & ID)
        End Select
    End Function

    ''' <summary>切换现有页面。</summary>
    Public Sub PageChange(ID As FormMain.PageSubType)
        If PageID = ID Then Return
        AniControlEnabled += 1
        IsPageSwitched = True
        Try
            PageChangeRun(PageGet(ID))
            PageID = ID
        Catch ex As Exception
            Logger.Error(ex, $"切换玄剑子页面失败（ID {ID}）")
        Finally
            AniControlEnabled -= 1
        End Try
    End Sub

    Private Shared Sub PageChangeRun(Target As MyPageRight)
        AniStop("FrmMain PageChangeRight")
        If Target.Parent IsNot Nothing Then Target.SetValue(ContentPresenter.ContentProperty, Nothing)
        FrmMain.PageRight = Target
        CType(FrmMain.PanMainRight.Child, MyPageRight).PageOnExit()
        AniStart({
                         AaCode(Sub()
                                    CType(FrmMain.PanMainRight.Child, MyPageRight).PageOnForceExit()
                                    FrmMain.PanMainRight.Child = FrmMain.PageRight
                                    FrmMain.PageRight.Opacity = 0
                                End Sub, 130),
                         AaCode(Sub()
                                    FrmMain.PageRight.Opacity = 1
                                    FrmMain.PageRight.PageOnEnter()
                                End Sub, 30, True)
                     }, "PageLeft PageChange")
    End Sub

End Class
