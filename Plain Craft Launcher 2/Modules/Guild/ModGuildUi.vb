Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media

''' <summary>
''' 玄剑账号相关的界面：未登录时的全屏遮挡层，以及导航红点。
''' 遮挡层用纯代码构建，避免改动 FormMain.xaml 的既有布局。
''' </summary>
Public Module ModGuildUi

    Private GateRoot As Border = Nothing
    Private GateStatus As TextBlock = Nothing
    Private GateLoginBtn As Button = Nothing
    Private GateBusy As Boolean = False

#Region "遮挡层"

    ''' <summary>显示遮挡层，阻止未登录用户使用启动器。可在任意线程调用。</summary>
    Public Sub ShowGate(Message As String)
        RunInUi(Sub()
                    If GateRoot Is Nothing Then BuildGate()
                    If Message IsNot Nothing Then GateStatus.Text = Message
                    GateRoot.Visibility = Visibility.Visible
                    GateLoginBtn.IsEnabled = True
                End Sub)
    End Sub

    ''' <summary>隐藏遮挡层。</summary>
    Public Sub HideGate()
        RunInUi(Sub()
                    If GateRoot IsNot Nothing Then GateRoot.Visibility = Visibility.Collapsed
                End Sub)
    End Sub

    ''' <summary>更新遮挡层上的状态文字。</summary>
    Public Sub SetGateStatus(Text As String)
        RunInUi(Sub()
                    If GateStatus IsNot Nothing Then GateStatus.Text = Text
                End Sub)
    End Sub

    Private Sub BuildGate()
        If FrmMain Is Nothing Then Return
        GateRoot = New Border With {
            .Background = New SolidColorBrush(Color.FromArgb(246, 13, 22, 38)),
            .Visibility = Visibility.Collapsed,
            .Margin = New Thickness(-10)
        }

        Dim Stack As New StackPanel With {
            .HorizontalAlignment = HorizontalAlignment.Center,
            .VerticalAlignment = VerticalAlignment.Center,
            .MaxWidth = 520
        }

        Stack.Children.Add(New TextBlock With {
            .Text = "PCL2 玄剑公会定制版",
            .FontSize = 26,
            .FontWeight = FontWeights.SemiBold,
            .Foreground = Brushes.White,
            .HorizontalAlignment = HorizontalAlignment.Center,
            .Margin = New Thickness(0, 0, 0, 10)
        })
        Stack.Children.Add(New TextBlock With {
            .Text = "使用玄剑公会账号登录后即可使用下载、启动与公会功能",
            .FontSize = 13,
            .Foreground = New SolidColorBrush(Color.FromRgb(147, 164, 196)),
            .HorizontalAlignment = HorizontalAlignment.Center,
            .TextWrapping = TextWrapping.Wrap,
            .TextAlignment = TextAlignment.Center
        })
        GateStatus = New TextBlock With {
            .Text = "正在检查登录状态……",
            .FontSize = 13,
            .Foreground = New SolidColorBrush(Color.FromRgb(147, 164, 196)),
            .HorizontalAlignment = HorizontalAlignment.Center,
            .TextWrapping = TextWrapping.Wrap,
            .TextAlignment = TextAlignment.Center,
            .Margin = New Thickness(0, 18, 0, 22)
        }
        Stack.Children.Add(GateStatus)

        Dim BtnRow As New StackPanel With {
            .Orientation = Orientation.Horizontal,
            .HorizontalAlignment = HorizontalAlignment.Center
        }
        GateLoginBtn = MakeGateButton("登录玄剑账号", 150, True)
        AddHandler GateLoginBtn.Click, Sub(sender As Object, e As RoutedEventArgs) StartLoginFromGate()
        BtnRow.Children.Add(GateLoginBtn)
        Dim BtnExit = MakeGateButton("退出", 110, False)
        AddHandler BtnExit.Click, Sub(sender As Object, e As RoutedEventArgs)
                                      If FrmMain IsNot Nothing Then FrmMain.EndProgram(False)
                                  End Sub
        BtnExit.Margin = New Thickness(14, 0, 0, 0)
        BtnRow.Children.Add(BtnExit)
        Stack.Children.Add(BtnRow)

        Stack.Children.Add(New TextBlock With {
            .Text = "账号即网站 https://xuanjian.top 的登录账号，登录会在浏览器中完成",
            .FontSize = 11.5,
            .Foreground = New SolidColorBrush(Color.FromRgb(110, 126, 154)),
            .HorizontalAlignment = HorizontalAlignment.Center,
            .Margin = New Thickness(0, 20, 0, 0),
            .TextWrapping = TextWrapping.Wrap,
            .TextAlignment = TextAlignment.Center
        })

        GateRoot.Child = Stack
        FrmMain.PanBack.Children.Add(GateRoot)
    End Sub

    Private Function MakeGateButton(Text As String, Width As Integer, Highlight As Boolean) As Button
        Dim Btn As New Button With {
            .Content = Text,
            .Width = Width,
            .Height = 36,
            .FontSize = 13.5,
            .Cursor = Cursors.Hand,
            .Foreground = Brushes.White,
            .BorderThickness = New Thickness(0),
            .Background = If(Highlight,
                             New SolidColorBrush(Color.FromRgb(11, 91, 203)),
                             New SolidColorBrush(Color.FromRgb(45, 58, 82)))
        }
        Return Btn
    End Function

    ''' <summary>点击遮挡层上的登录按钮。</summary>
    Private Sub StartLoginFromGate()
        If GateBusy Then Return
        GateBusy = True
        GateLoginBtn.IsEnabled = False
        SetGateStatus("正在打开浏览器，请在网页中确认授权……")
        RunInNewThread(
            Sub()
                Dim Ok As Boolean = False
                Try
                    Ok = ModGuild.StartLogin(Sub(Msg) SetGateStatus(Msg))
                Catch ex As Exception
                    Logger.Error(ex, "公会账号登录失败")
                End Try
                If Ok Then
                    ModGuild.LoadProfile()
                    ModGuild.HeartbeatStart()
                    RefreshDots()
                    HideGate()
                    Try
                        If FrmLaunchRight IsNot Nothing Then FrmLaunchRight.RefreshGuild()
                        If FrmGuildAccount IsNot Nothing Then FrmGuildAccount.RefreshAll()
                    Catch ex As Exception
                        Logger.Warn(ex, "刷新玄剑公会页面失败")
                    End Try
                    Hint("已登录玄剑公会账号：" & ModGuild.DisplayName, HintType.Green)
                Else
                    SetGateStatus("登录未完成，请重试。")
                    GateLoginBtn.IsEnabled = True
                End If
                GateBusy = False
            End Sub, "GuildLogin", ThreadPriority.Normal)
    End Sub

#End Region

#Region "导航红点"

    ''' <summary>根据未读数量刷新顶部「玄剑」导航项标题上的红点。</summary>
    Public Sub RefreshDots()
        If FrmMain Is Nothing Then Return
        Dim Unread As Integer = 0
        Dim Sync As Newtonsoft.Json.Linq.JObject = ModGuild.SyncCache
        If Sync IsNot Nothing Then
            Dim Noti = TryCast(Sync("notifications"), Newtonsoft.Json.Linq.JObject)
            If Noti IsNot Nothing Then Unread += CInt(If(Noti.Value(Of Integer?)("unread"), 0))
            For Each Key In {"announcements", "dailies", "decisions", "wiki"}
                Dim Node = TryCast(Sync(Key), Newtonsoft.Json.Linq.JObject)
                If Node IsNot Nothing Then Unread += CInt(If(Node.Value(Of Integer?)("count"), 0))
            Next
        End If
        Dim Title = If(Unread > 0, $"玄剑（{Unread}）", "玄剑")
        RunInUi(
            Sub()
                Try
                    FrmMain.BtnTitleSelect5.Text = Title
                Catch ex As Exception
                    Logger.Warn(ex, "刷新玄剑导航红点失败")
                End Try
            End Sub)
    End Sub

#End Region

End Module
