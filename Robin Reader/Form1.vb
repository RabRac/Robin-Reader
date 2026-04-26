Imports System.IO
Imports System.Speech.Synthesis
Imports System.Windows.Forms.VisualStyles.VisualStyleElement
Imports System.Windows.Forms.VisualStyles.VisualStyleElement.Button
Imports System.Windows.Forms.VisualStyles.VisualStyleElement.ToolBar
Imports System.Drawing.Printing
Public Class Form1
    Private isSpeaking As Boolean = False
    Private synth As New SpeechSynthesizer()
    Private ttsEnabled As Boolean = False
    Dim useFemale As Boolean = True
    Dim printDoc As New PrintDocument()
    Dim printText As String
    Dim printCharIndex As Integer = 0
    Private Class FileInfo
        Public Property FileName As String
        Public Property FilePath As String
        Public Property FileType As String
        Public Property IsDirty As Boolean
    End Class

    ' Add these fields at the top of the class
    Private spellDictionary As HashSet(Of String) = New HashSet(Of String)(New String() {"the", "and", "is", "in", "it", "you", "that", "he", "was", "for", "on", "are", "with", "as", "I", "his", "they", "be", "at", "one", "have", "this", "from", "or", "had", "by", "not", "word", "but", "what", "some", "we", "can", "out", "other", "were", "all", "there", "when", "up", "use", "your", "how", "said", "an", "each", "she"})
    Private misspelledWords As New List(Of (Start As Integer, Length As Integer, Word As String))
    Private spellContextMenu As New ContextMenuStrip()
    Private currentMisspelledWord As String = Nothing
    ' Path to Dictionary.txt
    Private wordsFilePath As String = IO.Path.Combine(Application.StartupPath, "Dictionary.txt")

    ' Highlight misspelled words in RichTextBox1
    Private Sub RichTextBox1_TextChanged(sender As Object, e As EventArgs)
        misspelledWords.Clear()
        Dim text = RichTextBox1.Text
        Dim words = System.Text.RegularExpressions.Regex.Matches(text, "\b\w+\b")
        For Each match As System.Text.RegularExpressions.Match In words
            Dim word = match.Value
            If Not spellDictionary.Contains(word.ToLower()) Then
                misspelledWords.Add((match.Index, match.Length, word))
            End If
        Next
    End Sub

    ' Show context menu with suggestions on right-click
    Private Sub RichTextBox1_MouseUp(sender As Object, e As MouseEventArgs) Handles RichTextBox1.MouseUp
        If e.Button = MouseButtons.Right Then

            spellContextMenu.Items.Clear()
            RichTextBox1.Focus()

            Dim pos = RichTextBox1.GetCharIndexFromPosition(e.Location)
            Dim found = False

            ' 🔍 Check for misspelled word
            For Each miss In misspelledWords
                If pos >= miss.Start AndAlso pos < miss.Start + miss.Length Then
                    found = True

                    Dim suggestions = GetSuggestions(miss.Word)

                    If suggestions.Count = 0 Then
                        spellContextMenu.Items.Add("No suggestions").Enabled = False
                    Else
                        For Each s In suggestions
                            spellContextMenu.Items.Add(s, Nothing,
                            Sub()
                                RichTextBox1.Select(miss.Start, miss.Length)
                                RichTextBox1.SelectedText = s
                                RichTextBox1_TextChanged(Nothing, Nothing)
                            End Sub)
                        Next
                    End If

                    spellContextMenu.Items.Add(New ToolStripSeparator())

                    spellContextMenu.Items.Add("Add to dictionary", Nothing,
                    Sub()
                        SaveWordToDictionary(miss.Word)
                        RichTextBox1_TextChanged(Nothing, Nothing)
                    End Sub)

                    Exit For
                End If
            Next

            ' ✅ ALWAYS add Cut/Copy/Paste
            spellContextMenu.Items.Add(New ToolStripSeparator())

            Dim cutItem = spellContextMenu.Items.Add("Cut", Nothing, Sub() RichTextBox1.Cut())
            Dim copyItem = spellContextMenu.Items.Add("Copy", Nothing, Sub() RichTextBox1.Copy())
            Dim pasteItem = spellContextMenu.Items.Add("Paste", Nothing, Sub() RichTextBox1.Paste())

            ' Optional: enable/disable properly
            cutItem.Enabled = RichTextBox1.SelectionLength > 0
            copyItem.Enabled = RichTextBox1.SelectionLength > 0
            pasteItem.Enabled = Clipboard.ContainsText()

            spellContextMenu.Show(RichTextBox1, e.Location)
        End If
    End Sub

    ' Replace the misspelled word with the selected suggestion (fixes cursor/replace bug)
    Private Sub Suggestion_Click(sender As Object, e As EventArgs)
        Dim menuItem = CType(sender, ToolStripMenuItem)
        Dim replacement = menuItem.Text
        ' Find the word under the cursor, not just the first occurrence
        Dim selStart = RichTextBox1.SelectionStart
        Dim wordStart As Integer = -1
        Dim wordLen As Integer = 0
        For Each miss In misspelledWords
            If selStart >= miss.Start AndAlso selStart <= miss.Start + miss.Length Then
                wordStart = miss.Start
                wordLen = miss.Length
                Exit For
            End If
        Next
        ' If not found by selection, fall back to currentMisspelledWord
        If wordStart = -1 Then
            wordStart = RichTextBox1.Text.IndexOf(currentMisspelledWord)
            wordLen = currentMisspelledWord.Length
        End If
        If wordStart >= 0 Then
            RichTextBox1.Select(wordStart, wordLen)
            RichTextBox1.SelectedText = replacement
        End If
        RichTextBox1_TextChanged(Nothing, Nothing) ' Re-run spell check
    End Sub

    ' Simple suggestion logic: words in dictionary with Levenshtein distance <= 2
    Private Function GetSuggestions(word As String) As List(Of String)
        Dim suggestions As New List(Of String)()
        For Each dictWord In spellDictionary
            If LevenshteinDistance(word.ToLower(), dictWord) <= 2 Then
                suggestions.Add(dictWord)
            End If
        Next
        Return suggestions
    End Function

    ' Levenshtein distance implementation
    Private Function LevenshteinDistance(s As String, t As String) As Integer
        Dim n = s.Length
        Dim m = t.Length
        Dim d(n, m) As Integer
        If n = 0 Then Return m
        If m = 0 Then Return n
        For i = 0 To n
            d(i, 0) = i
        Next
        For j = 0 To m
            d(0, j) = j
        Next
        For i = 1 To n
            For j = 1 To m
                Dim cost = If(s(i - 1) = t(j - 1), 0, 1)
                d(i, j) = Math.Min(Math.Min(d(i - 1, j) + 1, d(i, j - 1) + 1), d(i - 1, j - 1) + cost)
            Next
        Next
        Return d(n, m)
    End Function

    ' Optional: Add event handler for RichTextBox1 in constructor or Load


    ' Load dictionary from Words.txt into cache ONCE at startup
    Private Sub LoadDictionary()
        spellDictionary.Clear()
        If IO.File.Exists(wordsFilePath) Then
            For Each line In IO.File.ReadAllLines(wordsFilePath)
                Dim word = line.Trim().ToLower()
                If word <> "" Then spellDictionary.Add(word)
            Next
        End If
    End Sub

    ' Add a word to the cache and persist to file in alphabetical order
    Private Sub SaveWordToDictionary(word As String)
        word = word.Trim().ToLower()
        If word = "" OrElse spellDictionary.Contains(word) Then Return
        spellDictionary.Add(word)
        ' Save to file in alphabetical order
        Dim allWords = spellDictionary.ToList()
        allWords.Sort()
        IO.File.WriteAllLines(wordsFilePath, allWords)
    End Sub

    ' Add word to dictionary and persist to file
    Private Sub AddToDictionary_Click(sender As Object, e As EventArgs)
        If currentMisspelledWord IsNot Nothing Then
            SaveWordToDictionary(currentMisspelledWord)
            RichTextBox1_TextChanged(Nothing, Nothing)
        End If
    End Sub








    Private Sub SpeakDone(sender As Object, e As SpeakCompletedEventArgs)

        isSpeaking = False

    End Sub
    Public Sub New()
        InitializeComponent()

        ' Needed so Form can detect spacebar before controls eat it
        Me.KeyPreview = True

    End Sub

    Private fileMap As New Dictionary(Of RichTextBox, FileInfo)

    Private MainFile As String

    Private Sub NewToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles NewToolStripMenuItem.Click
        Dim fileName As String = InputBox("Enter new file name:", "New File")
        If String.IsNullOrWhiteSpace(fileName) Then Exit Sub

        For Each c In IO.Path.GetInvalidFileNameChars()
            fileName = fileName.Replace(c, "")
        Next

        If fileName.Trim() = "" Then Exit Sub

        fileMap(RichTextBox1) = New FileInfo With {
        .FileName = fileName,
        .FilePath = "",   ' IMPORTANT: no path yet = forces Save As
        .FileType = "NEW",
        .IsDirty = True
    }

        RichTextBox1.Clear()
    End Sub

    Private Sub SaveToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles SaveToolStripMenuItem.Click
        If fileMap.ContainsKey(RichTextBox1) Then

            Dim info = fileMap(RichTextBox1)

            If String.IsNullOrWhiteSpace(info.FilePath) Then
                SaveAsFile1()
                Exit Sub
            End If

            If info.FilePath.ToLower().EndsWith(".rtf") Then
                RichTextBox1.SaveFile(info.FilePath, RichTextBoxStreamType.RichText)
            Else
                IO.File.WriteAllText(info.FilePath, RichTextBox1.Text)
            End If

            info.IsDirty = False
            fileMap(RichTextBox1) = info



        Else
            SaveAsFile1()
        End If
    End Sub

    Private Sub SaveAsFile1()

        Dim dlg As New SaveFileDialog()

        dlg.Filter = "Text File (*.txt)|*.txt|Rich Text File (*.rtf)|*.rtf"
        dlg.Title = "Save As"

        If dlg.ShowDialog() <> DialogResult.OK Then Exit Sub

        Dim filePath = dlg.FileName
        Dim fileName = IO.Path.GetFileName(filePath)

        If filePath.ToLower().EndsWith(".rtf") Then
            RichTextBox1.SaveFile(filePath, RichTextBoxStreamType.RichText)
        Else
            IO.File.WriteAllText(filePath, RichTextBox1.Text)
        End If

        fileMap(RichTextBox1) = New FileInfo With {
        .FileName = fileName,
        .FilePath = filePath,
        .FileType = IO.Path.GetExtension(filePath),
        .IsDirty = False
    }
    End Sub

    Private Sub SaveAsToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles SaveAsToolStripMenuItem.Click
        SaveAsFile1()
    End Sub

    Private Sub OpenToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles OpenToolStripMenuItem.Click
        Dim ofd As New OpenFileDialog()

        ofd.Filter = "Text Files (*.txt)|*.txt|Rich Text Files (*.rtf)|*.rtf"
        ofd.Title = "Open File"

        If ofd.ShowDialog() = DialogResult.OK Then

            If ofd.FileName.EndsWith(".rtf") Then
                RichTextBox1.LoadFile(ofd.FileName, RichTextBoxStreamType.RichText)
            Else
                RichTextBox1.LoadFile(ofd.FileName, RichTextBoxStreamType.PlainText)
            End If

        End If
    End Sub

    Private Sub RichTextBox1_KeyUp(sender As Object, e As KeyEventArgs) Handles RichTextBox1.KeyUp

        If Not ttsEnabled Then Exit Sub
        If e.KeyCode <> Keys.Space Then Exit Sub

        Dim text = RichTextBox1.Text
        Dim caret = RichTextBox1.SelectionStart

        Dim before = text.Substring(0, caret).TrimEnd()

        Dim i = before.LastIndexOf(" "c)
        Dim word = If(i = -1, before, before.Substring(i + 1))

        If word.Length > 0 Then
            synth.SpeakAsync(word)
        End If

    End Sub
    Private Sub Form1_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        LoadDictionary()
        AddHandler RichTextBox1.MouseUp, AddressOf RichTextBox1_MouseUp
        AddHandler RichTextBox1.TextChanged, AddressOf RichTextBox1_TextChanged
        RemoveHandler synth.SpeakCompleted, AddressOf SpeakDone
        AddHandler synth.SpeakCompleted, AddressOf SpeakDone
        AddHandler printDoc.PrintPage, AddressOf PrintPageHandler
        synth.Rate = -2
        ToolStripLabel2.Text = "Male Voice Chosen"
        ToolStripLabel1.Text = "Robin Reader Is Off"
    End Sub
    Private Sub PrintPageHandler(sender As Object, e As PrintPageEventArgs)

        Dim font As Font = RichTextBox1.Font
        Dim brush As New SolidBrush(Color.Black)

        Dim charsFitted As Integer
        Dim linesFilled As Integer

        e.Graphics.MeasureString(printText.Substring(printCharIndex),
                             font,
                             e.MarginBounds.Size,
                             StringFormat.GenericTypographic,
                             charsFitted,
                             linesFilled)

        e.Graphics.DrawString(printText.Substring(printCharIndex),
                          font,
                          brush,
                          e.MarginBounds,
                          StringFormat.GenericTypographic)

        printCharIndex += charsFitted

        If printCharIndex < printText.Length Then
            e.HasMorePages = True
        Else
            e.HasMorePages = False
            printCharIndex = 0
        End If

    End Sub
    Private Sub ToolStripButton1_Click(sender As Object, e As EventArgs) Handles ToolStripButton1.Click

        ttsEnabled = Not ttsEnabled

        If ttsEnabled Then
            ToolStripLabel1.Text = "Robin Reader Is On"
        Else
            ToolStripLabel1.Text = "Robin Reader Is Off"
            synth.SpeakAsyncCancelAll()
        End If


        ' ToolStripLabel1
    End Sub



    Private Sub Synth_SpeakProgress(sender As Object, e As SpeakProgressEventArgs)

        Me.Invoke(Sub()

                      Try
                          Dim start As Integer = e.CharacterPosition
                          Dim length As Integer = e.CharacterCount

                          RichTextBox1.Select(start, length)
                          RichTextBox1.SelectionBackColor = Color.Yellow
                          RichTextBox1.ScrollToCaret()

                      Catch
                      End Try

                  End Sub)

    End Sub
    Private Sub Synth_SpeakCompleted(sender As Object, e As SpeakCompletedEventArgs)

        Me.Invoke(Sub()

                      Dim pos As Integer = RichTextBox1.SelectionStart

                      RichTextBox1.SelectAll()
                      RichTextBox1.SelectionBackColor = Color.White

                      RichTextBox1.SelectionStart = pos
                      RichTextBox1.SelectionLength = 0

                  End Sub)

    End Sub

    Private Sub ToolStripButton2_Click(sender As Object, e As EventArgs) Handles ToolStripButton2.Click
        If synth.State = SynthesizerState.Speaking Then
            synth.SpeakAsyncCancelAll()
        End If

        synth.SpeakAsync(RichTextBox1.Text)
    End Sub

    Private Sub ToolStripButton3_Click(sender As Object, e As EventArgs) Handles ToolStripButton3.Click
        Try
            If useFemale Then
                ToolStripLabel2.Text = "Male Voice Chosen"
                ' Switch to Male
                For Each v In synth.GetInstalledVoices()
                    If v.VoiceInfo.Gender = VoiceGender.Male Then
                        synth.SelectVoice(v.VoiceInfo.Name)
                        Exit For
                    End If
                Next
                useFemale = False

            Else
                ' Switch to Female
                ToolStripLabel2.Text = "Female Voice Chosen"
                For Each v In synth.GetInstalledVoices()
                    If v.VoiceInfo.Gender = VoiceGender.Female Then
                        synth.SelectVoice(v.VoiceInfo.Name)
                        Exit For
                    End If
                Next
                useFemale = True
            End If

        Catch ex As Exception
            MessageBox.Show("No suitable voice found.")
        End Try
    End Sub

    Private Sub ToolStripLabel2_Click(sender As Object, e As EventArgs) Handles ToolStripLabel2.Click

    End Sub

    Private Sub ToolStripLabel1_Click(sender As Object, e As EventArgs) Handles ToolStripLabel1.Click

    End Sub

    Private Sub ToolStripMenuItem2_Click(sender As Object, e As EventArgs) Handles ToolStripMenuItem2.Click
        Dim fontDialog As New FontDialog()
        If fontDialog.ShowDialog() = DialogResult.OK Then
            RichTextBox1.Font = fontDialog.Font
        End If
    End Sub

    Private Sub ToolStripButton4_Click(sender As Object, e As EventArgs) Handles ToolStripButton4.Click
        Dim start As Integer = RichTextBox1.SelectionStart
        Dim length As Integer = RichTextBox1.SelectionLength

        If length = 0 Then
            MessageBox.Show("Please highlight some text first.")
            Exit Sub
        End If

        Dim textToSpeak As String = RichTextBox1.Text.Substring(start, length)

        synth.SpeakAsync(textToSpeak)
    End Sub

    Private Sub ToolStripButton5_Click(sender As Object, e As EventArgs) Handles ToolStripButton5.Click
        synth.SpeakAsyncCancelAll()
    End Sub

    Private Sub QuitToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles QuitToolStripMenuItem.Click
        Application.Exit()
    End Sub

    Private Sub AboutToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles AboutToolStripMenuItem.Click
        AboutBox1.Show()
    End Sub
    Public Class UndoRedoClass(Of T)
        Private UndoStack As Stack(Of T)
        Private RedoStack As Stack(Of T)

        Public CurrentItem As T
        Public Event UndoHappened As EventHandler(Of UndoRedoEventArgs)
        Public Event RedoHappened As EventHandler(Of UndoRedoEventArgs)

        Public Sub New()
            UndoStack = New Stack(Of T)
            RedoStack = New Stack(Of T)
        End Sub

        Public Sub Clear()
            UndoStack.Clear()
            RedoStack.Clear()
            CurrentItem = Nothing
        End Sub

        Public Sub AddItem(ByVal item As T)
            If CurrentItem IsNot Nothing Then UndoStack.Push(CurrentItem)
            CurrentItem = item
            RedoStack.Clear()
        End Sub

        Public Sub Undo()
            RedoStack.Push(CurrentItem)
            CurrentItem = UndoStack.Pop()
            RaiseEvent UndoHappened(Me, New UndoRedoEventArgs(CurrentItem))
        End Sub

        Public Sub Redo()
            UndoStack.Push(CurrentItem)
            CurrentItem = RedoStack.Pop
            RaiseEvent RedoHappened(Me, New UndoRedoEventArgs(CurrentItem))
        End Sub

        Public Function CanUndo() As Boolean
            Return UndoStack.Count > 0
        End Function

        Public Function CanRedo() As Boolean
            Return RedoStack.Count > 0
        End Function

        Public Function UndoItems() As List(Of T)
            Return UndoStack.ToList
        End Function

        Public Function RedoItems() As List(Of T)
            Return RedoStack.ToList
        End Function
    End Class

    Public Class UndoRedoEventArgs
        Inherits EventArgs

        Private _CurrentItem As Object
        Public ReadOnly Property CurrentItem() As Object
            Get
                Return _CurrentItem
            End Get
        End Property

        Public Sub New(ByVal currentItem As Object)
            _CurrentItem = currentItem
        End Sub
    End Class
    Public Class richtextboxex
        Inherits RichTextBox

    End Class
    Private Sub UndoToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles UndoToolStripMenuItem.Click
        RichTextBox1.Undo()
        RichTextBox1.Select()
    End Sub

    Private Sub RedoToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles RedoToolStripMenuItem.Click
        RichTextBox1.Redo()
        RichTextBox1.Select()
    End Sub

    Private Sub HelpContentToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles HelpContentToolStripMenuItem.Click
        Form2.Show()
    End Sub

    Private Sub PrintToolStripMenuItem_Click(sender As Object, e As EventArgs) Handles PrintToolStripMenuItem.Click

        printText = RichTextBox1.Text
        printCharIndex = 0



        Dim preview As New PrintPreviewDialog()
        preview.Document = printDoc
        preview.ShowDialog()
    End Sub
End Class

