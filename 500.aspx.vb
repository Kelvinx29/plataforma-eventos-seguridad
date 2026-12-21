Public Class Error500
    Inherits Page

    Protected lblCodigo As HtmlGenericControl

    Protected Sub Page_Load(sender As Object, e As EventArgs) Handles Me.Load
        Dim codigo As String = Request.QueryString("codigo")
        If String.IsNullOrEmpty(codigo) OrElse Not codigo.StartsWith("ERR-", StringComparison.Ordinal) Then
            ' Solo se acepta un código con formato ERR-XXXXXX (evita reflejar entradas arbitrarias).
            lblCodigo.InnerText = "ERR-??????"
        Else
            lblCodigo.InnerText = codigo
        End If
    End Sub
End Class
