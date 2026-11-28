Imports System.IO
Imports System.Linq
Imports Newtonsoft.Json.Linq

''' <summary>
''' 玄剑账号页：账号资料、在线人数、更新提醒、玄剑姬问答、公会投影库下载。
''' </summary>
Public Class PageGuild

    Private Shadows IsLoaded As Boolean = False
    Private ProjectionQuery As String = ""

    Private Sub PageGuild_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        PanBack.ScrollToHome()
        If IsLoaded Then Return
        IsLoaded = True
        RefreshAll()
    End Sub

    Public Sub RefreshAll()
        RunInNewThread(
            Sub()
                LoadAccount()
                LoadUpdates()
                LoadProjections(ProjectionQuery)
            End Sub, "GuildPageRefresh", ThreadPriority.BelowNormal)
    End Sub

#Region "账号与在线"

    Private Sub LoadAccount()
        Try
            Dim Json = ModGuild.ApiGet("/api/launcher/profile")
            Dim User = TryCast(Json("user"), JObject)
            Dim Member = TryCast(Json("member"), JObject)
            Dim Tasks = TryCast(Json("tasks"), JObject)
            Dim Online = TryCast(Json("online"), JObject)
            If User Is Nothing Then
                RunInUi(Sub() LabName.Text = "账号信息读取失败，请点刷新重试。")
                Return
            End If

            Dim Name = If(User.Value(Of String)("nickname"), User.Value(Of String)("username"))
            Dim Title = User.Value(Of String)("title")
            Dim Contribution = User.Value(Of Decimal?)("contribution")
            Dim GameId = User.Value(Of String)("game_id")
            Dim IsMem = Member IsNot Nothing AndAlso Member.Value(Of Boolean?)("is_member") = True
            Dim Reason = If(Member Is Nothing, "", Member.Value(Of String)("reason"))

            Dim Lines As New List(Of String)
            Lines.Add($"游戏 ID：{If(String.IsNullOrEmpty(GameId), "未绑定", GameId)}")
            If Not String.IsNullOrEmpty(Title) Then Lines.Add($"当前头衔：{Title}")
            If Contribution.HasValue Then Lines.Add($"累计贡献点：{Contribution.Value:0.##}")
            Lines.Add($"成员状态：{MemberText(IsMem, Reason)}")
            If Tasks IsNot Nothing Then
                Lines.Add($"任务：进行中 {CInt(If(Tasks.Value(Of Integer?)("pending"), 0))} / 已完成 {CInt(If(Tasks.Value(Of Integer?)("completed"), 0))} / 可领取 {CInt(If(Tasks.Value(Of Integer?)("available"), 0))}")
            End If

            RunInUi(
                Sub()
                    LabName.Text = Name
                    LabInfo.Text = String.Join(vbCrLf, Lines)
                    If Online IsNot Nothing Then
                        Dim Win = CInt(If(Online.Value(Of Integer?)("window_minutes"), 15))
                        LabOnline.Text =
                            $"启动器在线：{CInt(If(Online.Value(Of Integer?)("launcher"), 0))} 人{vbCrLf}" &
                            $"游戏内在线：{CInt(If(Online.Value(Of Integer?)("game"), 0))} 人{vbCrLf}" &
                            $"统计窗口：最近 {Win} 分钟有心跳的账号"
                    End If
                End Sub)
        Catch ex As Exception
            Logger.Warn(ex, "读取公会账号信息失败")
            RunInUi(Sub() LabName.Text = "无法连接玄剑官网，请检查网络后点刷新重试。")
        End Try
    End Sub

    Private Function MemberText(IsMem As Boolean, Reason As String) As String
        If IsMem Then Return "公会成员（已绑定游戏 ID）"
        Select Case Reason
            Case "frozen"
                Return "账号已被冻结"
            Case "no_game_id"
                Return "未绑定游戏 ID，不计为公会成员"
            Case "not_found"
                Return "账号不存在"
            Case Else
                Return "非公会成员"
        End Select
    End Function

#End Region

#Region "更新提醒"

    Private Sub LoadUpdates()
        Try
            Dim Json = ModGuild.LoadSync()
            If Json Is Nothing Then
                RunInUi(Sub() LabUpdates.Text = "读取更新提醒失败，请点刷新重试。")
                Return
            End If
            Dim Announcements = TryCast(Json("announcements"), JObject)
            Dim Dailies = TryCast(Json("dailies"), JObject)
            Dim Decisions = TryCast(Json("decisions"), JObject)
            Dim Wiki = TryCast(Json("wiki"), JObject)
            Dim Notifications = TryCast(Json("notifications"), JObject)

            Dim Rows As New List(Of Tuple(Of String, Integer, String))
            Rows.Add(Tuple.Create("公告", Count(Announcements), "/announcements"))
            Rows.Add(Tuple.Create("公会日报", Count(Dailies), "/posts?type=daily"))
            Rows.Add(Tuple.Create("决策公示", Count(Decisions), "/posts?type=decision"))
            Rows.Add(Tuple.Create("Wiki 词条更新", Count(Wiki), "/wiki"))
            If Notifications IsNot Nothing Then
                Rows.Add(Tuple.Create("站内未读通知", CInt(If(Notifications.Value(Of Integer?)("unread"), 0)), "/notifications"))
            End If

            RunInUi(
                Sub()
                    LabUpdates.Text = "最近 7 天内需要关注的内容（点击「查看」在浏览器打开）："
                    PanUpdates.Children.Clear()
                    For Each Row In Rows
                        Dim Line As New TextBlock With {
                            .Text = $"{Row.Item1}：{Row.Item2} 条",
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
                        If Row.Item2 <= 0 Then Continue For
                        Dim Btn = MakeLinkButton($"{Row.Item1}（{Row.Item2}）", ModGuild.GuildSite & Row.Item3)
                        BtnRow.Children.Add(Btn)
                    Next
                    If BtnRow.Children.Count > 0 Then PanUpdates.Children.Add(BtnRow)
                End Sub)
        Catch ex As Exception
            Logger.Warn(ex, "读取公会更新提醒失败")
            RunInUi(Sub() LabUpdates.Text = "无法连接玄剑官网，请检查网络后点刷新重试。")
        End Try
    End Sub

    Private Function Count(Node As JObject) As Integer
        If Node Is Nothing Then Return 0
        Return CInt(If(Node.Value(Of Integer?)("count"), 0))
    End Function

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

#End Region

#Region "玄剑姬"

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
                    Ok = Json.Value(Of Boolean?)("ok") = True
                    RunInUi(
                        Sub()
                            If Ok Then
                                LabAnswer.Text = If(Json.Value(Of String)("answer"), "（没有收到回答内容）")
                                If Json.Value(Of Boolean?)("abstained") = True Then
                                    LabAnswer.Text &= vbCrLf & vbCrLf & "（知识库中没有足够资料，玄剑姬选择不作答）"
                                End If
                                Dim Sources = TryCast(Json("sources"), JArray)
                                If Sources IsNot Nothing Then
                                    For Each Source In Sources
                                        Dim Obj = TryCast(Source, JObject)
                                        If Obj Is Nothing Then Continue For
                                        Dim TitleText = If(Obj.Value(Of String)("title"), "参考资料")
                                        Dim Url = Obj.Value(Of String)("url")
                                        If String.IsNullOrEmpty(Url) Then
                                            PanSources.Children.Add(New TextBlock With {.Text = "· " & TitleText, .FontSize = 12.5, .Margin = New Thickness(0, 2, 0, 0)})
                                        Else
                                            PanSources.Children.Add(MakeLinkButton(TitleText, If(Url.StartsWith("http"), Url, ModGuild.GuildSite & Url)))
                                        End If
                                    Next
                                End If
                            Else
                                LabAnswer.Text = "提问失败：" & If(Json.Value(Of String)("error"), "请稍后重试")
                            End If
                        End Sub)
                Catch ex As Exception
                    Logger.Warn(ex, "玄剑姬提问失败")
                    RunInUi(Sub() LabAnswer.Text = "提问失败：" & ex.Message)
                Finally
                    RunInUi(Sub() BtnAsk.IsEnabled = True)
                End Try
            End Sub, "GuildAsk", ThreadPriority.Normal)
    End Sub

    Private Sub BtnAskClear_Click(sender As Object, e As MouseButtonEventArgs)
        LabAnswer.Text = ""
        PanSources.Children.Clear()
    End Sub

#End Region

#Region "投影库"

    Private Sub BtnProj_Click(sender As Object, e As MouseButtonEventArgs)
        ProjectionQuery = If(TxtProj.Text, "").Trim()
        LabProj.Text = "正在搜索……"
        PanProj.Children.Clear()
        RunInNewThread(Sub() LoadProjections(ProjectionQuery), "GuildProj", ThreadPriority.Normal)
    End Sub

    Private Sub LoadProjections(Query As String)
        Try
            Dim Path = "/api/projections?limit=12"
            If Not String.IsNullOrEmpty(Query) Then Path &= "&q=" & Uri.EscapeDataString(Query)
            Dim Json = ModGuild.ApiGet(Path)
            Dim Items = TryCast(Json("projections"), JArray)
            Dim Total = CInt(If(Json.Value(Of Integer?)("total"), 0))

            RunInUi(
                Sub()
                    PanProj.Children.Clear()
                    If Items Is Nothing OrElse Items.Count = 0 Then
                        LabProj.Text = "没有搜到匹配的投影。"
                        Return
                    End If
                    LabProj.Text = $"共 {Total} 个投影，显示最新 {Items.Count} 个："
                    For Each Item In Items
                        Dim Obj = TryCast(Item, JObject)
                        If Obj Is Nothing Then Continue For
                        PanProj.Children.Add(MakeProjectionRow(Obj))
                    Next
                End Sub)
        Catch ex As Exception
            Logger.Warn(ex, "读取公会投影库失败")
            RunInUi(Sub() LabProj.Text = "读取失败：" & ex.Message)
        End Try
    End Sub

    Private Function MakeProjectionRow(Item As JObject) As FrameworkElement
        Dim Id = Item.Value(Of Integer?)("id")
        Dim Title = If(Item.Value(Of String)("title"), "未命名投影")
        Dim Author = If(Item.Value(Of String)("author_nickname"), Item.Value(Of String)("author_username"))
        Dim Downloads = CInt(If(Item.Value(Of Integer?)("downloads"), 0))
        Dim Tags = TryCast(Item("tags"), JArray)
        Dim TagText = If(Tags Is Nothing, "", String.Join(" / ", Tags.Select(Function(T) T.ToString())))

        Dim Row As New Grid With {.Margin = New Thickness(0, 4, 0, 4), .MinHeight = 46}
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

        Dim Info As New StackPanel
        Dim TitleBlock As New TextBlock With {.Text = Title, .FontSize = 13.5, .FontWeight = FontWeights.SemiBold}
        Dim MetaBlock As New TextBlock With {
            .Text = $"#{Id} · {Author} · 下载 {Downloads} 次" & If(String.IsNullOrEmpty(TagText), "", " · " & TagText),
            .FontSize = 11.5,
            .Margin = New Thickness(0, 2, 0, 0),
            .TextTrimming = TextTrimming.CharacterEllipsis
        }
        MetaBlock.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush2")
        Info.Children.Add(TitleBlock)
        Info.Children.Add(MetaBlock)
        Grid.SetColumn(Info, 0)
        Row.Children.Add(Info)

        Dim Btn As New Button With {
            .Content = "下载",
            .Height = 30,
            .Padding = New Thickness(14, 0, 14, 0),
            .FontSize = 12.5,
            .Cursor = Cursors.Hand,
            .VerticalAlignment = VerticalAlignment.Center
        }
        Btn.SetResourceReference(Control.BackgroundProperty, "ColorBrush7")
        Btn.SetResourceReference(Control.ForegroundProperty, "ColorBrush1")
        AddHandler Btn.Click, Sub(sender As Object, e As RoutedEventArgs) DownloadProjection(Id, Title, Btn)
        Grid.SetColumn(Btn, 1)
        Row.Children.Add(Btn)
        Return Row
    End Function

    Private Sub DownloadProjection(Id As Integer?, Title As String, Btn As Button)
        If Id Is Nothing Then Return
        Btn.IsEnabled = False
        Btn.Content = "获取中……"
        RunInNewThread(
            Sub()
                Try
                    Dim Json = ModGuild.ApiPost($"/api/projections/{Id}/download", New JObject)
                    Dim Url = Json.Value(Of String)("url")
                    If String.IsNullOrEmpty(Url) Then Throw New Exception("没有拿到下载地址")
                    Dim Folder = SchematicsFolder()
                    Dim SafeName = String.Join("_", Title.Split(IO.Path.GetInvalidFileNameChars()))
                    Dim LocalPath = IO.Path.Combine(Folder, SafeName & ".litematic")
                    NetDownloadByLoader({Url}, LocalPath)
                    RunInUi(
                        Sub()
                            Btn.Content = "已下载"
                            Hint($"已保存到 {LocalPath}", HintType.Green)
                        End Sub)
                Catch ex As Exception
                    Logger.Warn(ex, "下载公会投影失败")
                    RunInUi(
                        Sub()
                            Btn.Content = "下载"
                            Btn.IsEnabled = True
                            Hint("下载失败：" & ex.Message, HintType.Red)
                        End Sub)
                End Try
            End Sub, "GuildProjDownload", ThreadPriority.Normal)
    End Sub

    ''' <summary>投影保存目录：.minecraft\schematics，不存在时创建。</summary>
    Private Function SchematicsFolder() As String
        Dim McFolder = IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft")
        Dim Folder = IO.Path.Combine(McFolder, "schematics")
        If Not Directory.Exists(Folder) Then Directory.CreateDirectory(Folder)
        Return Folder
    End Function

#End Region

#Region "按钮"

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

#End Region

End Class
