Imports System.Windows.Input
Imports System.Windows.Media
Imports Newtonsoft.Json.Linq

''' <summary>
''' 玄剑 · 玄剑姬页：向公会知识库提问。
''' </summary>
Public Class PageGuildAsk

    Private Shadows IsLoaded As Boolean = False

    Private Sub PageGuildAsk_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        PanBack.ScrollToHome()
        If IsLoaded Then Return
        IsLoaded = True
    End Sub

    Private Sub BtnAsk_Click(sender As Object, e As MouseButtonEventArgs)
        Dim Question = If(TxtAsk.Text, "").Trim()
        If Question = "" Then
            Hint("请先输入要提问的内容", HintType.Red)
            TxtAsk.Focus()
            Return
        End If
        If Not BtnAsk.IsEnabled Then Return
        BtnAsk.IsEnabled = False
        LabAnswer.Text = "玄剑姬正在查阅公会资料……"
        PanSources.Children.Clear()
        RunInNewThread(
            Sub()
                Dim Ok As Boolean = False
                Try
                    Dim Json = ModGuild.Ask(Question)
                    Ok = Json IsNot Nothing AndAlso Json.Value(Of Boolean?)("ok") = True
                    RunInUi(
                        Sub()
                            If Ok Then
                                LabAnswer.Text = If(Json.Value(Of String)("answer"), "（没有收到回答内容）")
                                If Json.Value(Of Boolean?)("abstained") = True Then
                                    LabAnswer.Text &= vbCrLf & vbCrLf & "（知识库中没有足够资料，玄剑姬选择不作答）"
                                End If
                                RenderSources(Json)
                            Else
                                LabAnswer.Text = FriendlyError(If(Json Is Nothing, Nothing, Json.Value(Of String)("error")))
                            End If
                        End Sub)
                Catch ex As Exception
                    Logger.Warn(ex, "玄剑姬提问失败")
                    RunInUi(Sub() LabAnswer.Text = FriendlyError(ex.Message))
                Finally
                    RunInUi(Sub() BtnAsk.IsEnabled = True)
                End Try
            End Sub, "GuildAsk", ThreadPriority.Normal)
    End Sub

    ''' <summary>渲染引用来源。</summary>
    Private Sub RenderSources(Json As JObject)
        Dim Sources = TryCast(Json("sources"), JArray)
        If Sources Is Nothing Then Return
        For Each Source In Sources
            Dim Obj = TryCast(Source, JObject)
            If Obj Is Nothing Then Continue For
            Dim TitleText = If(Obj.Value(Of String)("title"), "参考资料")
            Dim Url = Obj.Value(Of String)("url")
            If String.IsNullOrEmpty(Url) Then
                PanSources.Children.Add(New TextBlock With {
                    .Text = "· " & TitleText,
                    .FontSize = 12.5,
                    .Margin = New Thickness(0, 2, 0, 0)
                })
            Else
                PanSources.Children.Add(MakeLinkButton(TitleText, If(Url.StartsWith("http"), Url, ModGuild.GuildSite & Url)))
            End If
        Next
    End Sub

    ''' <summary>把服务端返回的原始错误转成一句能看懂的话。</summary>
    Private Function FriendlyError(Raw As String) As String
        If String.IsNullOrEmpty(Raw) Then Return "提问失败，请稍后重试。"
        If Raw.Contains("Insufficient Balance") OrElse Raw.Contains("额度") Then
            Return "玄剑姬暂时不可用：服务端模型额度不足，请联系公会管理员充值后再试。"
        End If
        If Raw.Contains("rate_limited") OrElse Raw.Contains("速率") Then
            Return "提问太频繁了，请等一会儿再试。"
        End If
        If Raw.Contains("服务暂时不可用") Then
            Return "玄剑姬暂时不可用，请稍后再试。"
        End If
        If Raw.Contains("请先登录") OrElse Raw.Contains("UNAUTHORIZED") Then
            Return "登录已失效，请重新登录玄剑账号。"
        End If
        Dim Clean = Raw.Split(New String() {vbCrLf, vbLf}, StringSplitOptions.None)(0)
        If Clean.Length > 120 Then Clean = Clean.Substring(0, 120) & "……"
        Return "提问失败：" & Clean
    End Function

    Private Sub BtnAskClear_Click(sender As Object, e As MouseButtonEventArgs)
        LabAnswer.Text = "输入问题后点「提问」。"
        PanSources.Children.Clear()
    End Sub

    Private Function MakeLinkButton(Text As String, Url As String) As Button
        Dim Btn As New Button With {
            .Content = Text,
            .Height = 30,
            .Padding = New Thickness(12, 0, 12, 0),
            .Margin = New Thickness(0, 4, 8, 0),
            .FontSize = 12.5,
            .Cursor = Cursors.Hand
        }
        Btn.SetResourceReference(Control.BackgroundProperty, "ColorBrush7")
        Btn.SetResourceReference(Control.ForegroundProperty, "ColorBrush1")
        AddHandler Btn.Click, Sub(sender As Object, e As RoutedEventArgs) OpenWebsite(Url)
        Return Btn
    End Function

End Class
