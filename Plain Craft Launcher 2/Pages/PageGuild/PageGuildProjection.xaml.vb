Imports System.Windows.Input
Imports System.Windows.Media
Imports Newtonsoft.Json.Linq

''' <summary>
''' 玄剑 · 投影库页：搜索公会投影并直接下载到 schematics。
''' </summary>
Public Class PageGuildProjection

    Private Shadows IsLoaded As Boolean = False
    Private Query As String = ""

    Private Sub PageGuildProjection_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        PanBack.ScrollToHome()
        If IsLoaded Then Return
        IsLoaded = True
        RefreshList()
    End Sub

    Private Sub BtnProj_Click(sender As Object, e As MouseButtonEventArgs)
        Query = If(TxtProj.Text, "").Trim()
        LabProj.Text = "正在搜索……"
        PanProj.Children.Clear()
        RefreshList()
    End Sub

    Private Sub RefreshList()
        RunInNewThread(
            Sub()
                Dim Total As Integer = 0
                Dim Items = ModGuildData.LoadProjections(Query, Total)
                RunInUi(Sub() Render(Items, Total))
            End Sub, "GuildProjection", ThreadPriority.Normal)
    End Sub

    Private Sub Render(Items As List(Of JObject), Total As Integer)
        PanProj.Children.Clear()
        If Items Is Nothing OrElse Items.Count = 0 Then
            LabProj.Text = If(String.IsNullOrEmpty(Query), "投影库暂时没有内容。", "没有搜到匹配的投影。")
            Return
        End If
        LabProj.Text = $"共 {Total} 个投影，显示最新 {Items.Count} 个："
        For Each Item In Items
            PanProj.Children.Add(MakeRow(Item))
        Next
    End Sub

    Private Function MakeRow(Item As JObject) As FrameworkElement
        Dim Row As New Grid With {
            .Margin = New Thickness(0, 4, 0, 4),
            .MinHeight = 46
        }
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

        Dim Info As New StackPanel
        Info.Children.Add(New TextBlock With {
            .Text = ModGuildData.ProjectionTitle(Item),
            .FontSize = 13.5,
            .FontWeight = FontWeights.SemiBold
        })
        Dim Meta As New TextBlock With {
            .Text = ModGuildData.ProjectionMetaText(Item),
            .FontSize = 11.5,
            .Margin = New Thickness(0, 2, 0, 0),
            .TextTrimming = TextTrimming.CharacterEllipsis
        }
        Meta.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush2")
        Info.Children.Add(Meta)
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
        Dim Id = Item.Value(Of Integer?)("id")
        Dim TitleText = ModGuildData.ProjectionTitle(Item)
        AddHandler Btn.Click, Sub(sender As Object, e As RoutedEventArgs) Download(Id, TitleText, Btn)
        Grid.SetColumn(Btn, 1)
        Row.Children.Add(Btn)
        Return Row
    End Function

    Private Sub Download(Id As Integer?, Title As String, Btn As Button)
        If Id Is Nothing Then Return
        Btn.IsEnabled = False
        Btn.Content = "获取中……"
        RunInNewThread(
            Sub()
                Try
                    Dim LocalPath = ModGuildData.DownloadProjection(Id, Title)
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
            End Sub, "GuildProjectionDownload", ThreadPriority.Normal)
    End Sub

End Class
