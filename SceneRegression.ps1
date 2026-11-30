param([string]$Node='node',[string]$FirstPackage,[string]$SecondPackage,[string]$HiddenArtworkFixture)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 if(($FirstPackage -and -not $SecondPackage) -or ($SecondPackage -and -not $FirstPackage)){throw 'Provide both package paths.'}
 foreach($test in @('SceneOverlayTests.cjs','SceneTimeTests.mjs','SceneHealthTests.cjs')){& $Node $test;if($LASTEXITCODE -ne 0){throw "$test failed"}}
 & .\BuildCheck.ps1 SceneThumbnailTests
 & .\SceneThumbnailTests.exe
 if($LASTEXITCODE -ne 0){throw 'Thumbnail tests failed'}
 if($FirstPackage){
  & .\BuildCheck.ps1 SceneSwitchTests
  & .\SceneSwitchTests.exe $FirstPackage $SecondPackage
  if($LASTEXITCODE -ne 0){throw 'Scene switching failed'}
  & .\BuildCheck.ps1 SceneRecoveryTests
  & .\SceneRecoveryTests.exe $FirstPackage
  if($LASTEXITCODE -ne 0){throw 'Controller recovery failed'}
  if($HiddenArtworkFixture){
   & .\BuildCheck.ps1 SceneSafetyTests
   & .\SceneSafetyTests.exe $FirstPackage $HiddenArtworkFixture
   if($LASTEXITCODE -ne 0){throw 'Scene rejection failed'}
  }
 }
} finally {Pop-Location}
