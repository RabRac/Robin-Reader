Public NotInheritable Class AboutBox1

    Private Sub AboutBox1_Load(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles MyBase.Load
        ' Set the title of the form.
        Dim ApplicationTitle As String
        If My.Application.Info.Title <> "" Then
            ApplicationTitle = My.Application.Info.Title
        Else
            ApplicationTitle = System.IO.Path.GetFileNameWithoutExtension(My.Application.Info.AssemblyName)
        End If
        Me.Text = String.Format("About {0}", ApplicationTitle)
        ' Initialize all of the text displayed on the About Box.
        ' TODO: Customize the application's assembly information in the "Application" pane of the project 
        '    properties dialog (under the "Project" menu).
        Me.LabelProductName.Text = My.Application.Info.ProductName
        Me.LabelVersion.Text = String.Format("Version {0}", My.Application.Info.Version.ToString)
        Me.LabelCopyright.Text = "Software.Copyright© Sterlingstar"
        Me.LabelCompanyName.Text = "Sterlingstar Email robindrinkwine@gmail.com"
        Me.TextBoxDescription.Text = "Robin Reader is a free and open-source Robin reader application developed by Sterlingstar. It supports formats, Rich text Files, Text Files, providing users with a versatile reading experience this reader has text to speech by Copyright© Microsoft System.Speech. The application features a user-friendly interface, Robin Reader is designed to enhance the reading experience on Windows OS, making it accessible to a wide range of users. For more information or to contribute to the project, please contact us at robindrinkwine@gmail.com"
    End Sub

    Private Sub OKButton_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles OKButton.Click
        Me.Close()
    End Sub

End Class
