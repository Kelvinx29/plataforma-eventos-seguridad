Imports System
Imports System.Reflection
Imports System.Runtime.CompilerServices
Imports System.Runtime.InteropServices

' La información general sobre un ensamblado se controla mediante el siguiente 
' conjunto de atributos. Cambie los valores de estos atributos para modificar la información
' asociada con un ensamblado.

' Revisar los valores de los atributos del ensamblado
<Assembly: AssemblyTitle("lab_1")>
<Assembly: AssemblyDescription("")>
<Assembly: AssemblyCompany("HP")>
<Assembly: AssemblyProduct("lab_1")>
<Assembly: AssemblyCopyright("Copyright © HP 2026")>
<Assembly: AssemblyTrademark("")>

<Assembly: ComVisible(False)>

' Permite a lab_1.Tests ejercitar los miembros Friend de la BLL (validadores de reglas, etc.).
<Assembly: InternalsVisibleTo("lab_1.Tests")>

'El siguiente GUID es para el Id. typelib cuando este proyecto esté expuesto a COM
<Assembly: Guid("19bf3317-5929-4840-bb12-bffabae50d0a")>

' La información de versión de un ensamblado consta de los siguientes cuatro valores:
'
'      Major Version
'      Minor Version 
'      Build Number
'      Revision
'

<Assembly: AssemblyVersion("1.0.0.0")>
<Assembly: AssemblyFileVersion("1.0.0.0")>
