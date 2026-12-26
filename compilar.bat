set C=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /win32icon:icono.ico
%C% /out:SensiDPI.exe SensiDPI.cs Cristal.cs Actualizador.cs
%C% /out:Instalar_SensiDPI.exe /resource:SensiDPI.exe,app.exe Instalador.cs Cristal.cs
pause
