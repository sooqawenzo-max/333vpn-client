param([string]$Path='.\app\333.exe')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
[Windows.Forms.Application]::EnableVisualStyles()
$assembly=[Reflection.Assembly]::LoadFile((Resolve-Path -LiteralPath $Path).Path)
$assembly.GetType("Three.Program").GetMethod('Init').Invoke($null,@())
$panel=$assembly.GetType("Three.Panel333")
$binding=[Reflection.BindingFlags]'NonPublic,Instance'
$signal=New-Object Threading.EventWaitHandle($false,[Threading.EventResetMode]::AutoReset)
$ui=$panel.GetConstructors($binding)[0].Invoke(@($false,560,$signal.PSObject.BaseObject,$null))
try{
 $ui.Opacity=0
 $initialWidth=$ui.ClientSize.Width
 $ui.ShowInTaskbar=$false
 $panel.GetField('nextScan',$binding).SetValue($ui,[Double]::PositiveInfinity)
 $b=$panel.GetField('book',$binding).GetValue($ui)
 $n=$b.Nodes.Count
 Write-Output ("333 profile loaded locally: {0} entries. No HTTP or TUN." -f $n)
 $tick=New-Object Windows.Forms.Timer
 $tick.Interval=120
 $script:count=0
 $script:failure=''
 $tick.Add_Tick({
   try{
    $script:count+=1
    if($script:count -eq 1){$ui.WindowState=[Windows.Forms.FormWindowState]::Minimized}
    if($script:count -eq 2){
       if($ui.Visible){throw 'minimize to tray failed'}
       $tray=$panel.GetField('trayMenu',$binding).GetValue($ui)
       $popup=$tray.GetType().GetMethod('OnPopup',$binding)
       foreach($i in 1..3){
        $popup.Invoke($tray,@([EventArgs]::Empty))
        if($tray.MenuItems.Count -lt 6){throw 'tray menu missing'}
       }
       [Console]::WriteLine('OK tray menu rebuilt three times')
       $null=$signal.Set()
    }
    if($script:count -eq 14){
       if(!$ui.Visible -or $ui.WindowState -ne 'Normal'){throw 'restore failed'}
       $mini=$panel.GetMethod('SetCompact',$binding)
       $mini.Invoke($ui,@($true))
       if($ui.ClientSize.Width -ge $initialWidth){throw 'mini did not shrink'}
       $mini.Invoke($ui,@($false))
       if($ui.ClientSize.Width -ne $initialWidth){throw 'mini did not expand'}
       [Console]::WriteLine('OK mini mode resize and restore')
       $tick.Stop()
       $ui.Close()
    }
   }catch{
    $script:failure=$_.Exception.Message
    $tick.Stop()
    $ui.Close()
   }
 })
 $tick.Start()
 [Windows.Forms.Application]::Run($ui)
 $tick.Dispose()
 if($script:failure){throw $script:failure}
 if($script:count -ne 14){throw 'Unexpected shutdown'}
 Write-Output 'OK production form creation, Windows message loop, minimize to tray, restore signal, close'
}finally{
 $ui.Dispose()
 $signal.Dispose()
}
