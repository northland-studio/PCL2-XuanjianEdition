Imports System.Windows.Input
Imports System.Windows.Media

''' <summary>
''' 玄剑 · 账号页：账号资料、在线人数、更新提醒。
''' </summary>
Public Class PageGuildAccount

    Private Shadows IsLoaded As Boolean = False

    Private Sub PageGuildAccount_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        PanBack.ScrollToHome()
        If IsLoaded Then Return
        IsLoaded = True
        RefreshAll()
    End Sub

    Public Sub RefreshAll()
        RunInNewThread(
            Sub()
                Dim Snapshot = ModGuildData.LoadAccountSnapshot()
                Dim Rows = ModGuildData.LoadUpdates()
                RunInUi(Sub() Render(Snapshot, Rows))
            End Sub, "GuildAccountRefresh", ThreadPriority.BelowNormal)
    End Sub

    Private Sub Render(Snapshot As ModGuildData.AccountSnapshot, Rows As List(Of ModGuildData.UpdateRow))
        LabName.Text = If(String.IsNullOrEmpty(Snapshot.Name), "玄剑账号", Snapshot.Name)
        LabInfo.Text = ModGuildData.AccountLines(Snapshot)
        LabOnline.Text = ModGuildData.OnlineText(Snapshot)

        If Rows Is Nothing OrElse Rows.Count = 0 Then
            LabUpdates.Text = "读取更新提醒失败，请点刷新重试。"
            PanUpdates.Children.Clear()
            Return
        End If

        LabUpdates.Text = "最近 7 天内需要关注的内容（点击按钮在浏览器打开）："
        PanUpdates.Children.Clear()
        For Each Row In Rows
            Dim Line As New TextBlock With {
                .Text = $"{Row.Label}：{Row.Count} 条",
                .Margin = New Thickness(0, 3, 0, 0),
                .FontSize = 13
            }
            PanUpdates.Children.Add(Line)
        Next
        Dim BtnRow As New StackPanel With {
            .Orientation = Orientation.Horizontal,
            .Margin = New Thickness(0, 8, 0, 0)
        }
        For Each Row In Rows
            If Row.Count <= 0 Then Continue For
            BtnRow.Children.Add(MakeLinkButton($"{Row.Label}（{Row.Count}）", Row.Url))
        Next
        If BtnRow.Children.Count > 0 Then PanUpdates.Children.Add(BtnRow)
    End Sub

    ''' <summary>创建打开网页的按钮。</summary>
    Private Function MakeLinkButton(Text As String, Url As String) As Button
        Dim Btn As New Button With {
            .Content = Text,
            .Height = 30,
            .Padding = New Thickness(12, 0, 12, 0),
            .Margin = New Thickness(0, 0, 8, 0),
            .FontSize = 12.5,
            .Cursor = Cursors.Hand
        }
        Btn.SetResourceReference(Control.BackgroundProperty, "ColorBrush7")
        Btn.SetResourceReference(Control.ForegroundProperty, "ColorBrush1")
        AddHandler Btn.Click, Sub(sender As Object, e As RoutedEventArgs) OpenWebsite(Url)
        Return Btn
    End Function

    Private Sub BtnRefresh_Click(sender As Object, e As MouseButtonEventArgs)
        RefreshAll()
        Hint("正在刷新玄剑账号信息……", Log:=False)
    End Sub

    Private Sub BtnLogout_Click(sender As Object, e As MouseButtonEventArgs)
        If MyMsgBox("退出后需要重新登录才能继续使用启动器，确定退出吗？", "退出登录", "退出", "取消") <> 1 Then Return
        RunInNewThread(
            Sub()
                ModGuild.Logout()
                ModGuildUi.ShowGate("已退出登录，请重新登录玄剑账号。")
            End Sub, "GuildLogout", ThreadPriority.Normal)
    End Sub

    Private Sub BtnSite_Click(sender As Object, e As MouseButtonEventArgs)
        OpenWebsite(ModGuild.GuildSite)
    End Sub

End Class
