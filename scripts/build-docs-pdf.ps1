param(
    [Parameter(Mandatory = $true)][string]$RepositoryRoot,
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$SourceCommit
)

$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($RepositoryRoot).TrimEnd([IO.Path]::DirectorySeparatorChar)

function Get-Sha256Hex([string]$FilePath) {
    $algorithm = [Security.Cryptography.SHA256]::Create()
    $stream = [IO.File]::OpenRead($FilePath)
    try { return [BitConverter]::ToString($algorithm.ComputeHash($stream)).Replace('-', '') }
    finally {
        $stream.Dispose()
        $algorithm.Dispose()
    }
}

if ($Version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+(?:[-+][A-Za-z0-9.-]+)?$') { throw "Invalid documentation version: $Version" }
if ($SourceCommit -notmatch '^[0-9a-fA-F]{40,64}$') { throw 'A full source commit is required for the documentation PDF.' }

$siteRoot = [IO.Path]::GetFullPath((Join-Path $root '_site'))
$docsRoot = [IO.Path]::GetFullPath((Join-Path $siteRoot 'docs'))
$sourceDocsRoot = [IO.Path]::GetFullPath((Join-Path $root 'docs'))
$sourceSiteRoot = [IO.Path]::GetFullPath((Join-Path $sourceDocsRoot 'site'))
$siteIndex = [IO.Path]::GetFullPath((Join-Path $siteRoot 'index.html'))
$publicSiteBase = 'https://ding-ding-projects.github.io/aws-app-deployer-dotnet/'
$outputRoot = [IO.Path]::GetFullPath((Join-Path $root 'output\pdf'))
$outputPrefix = $root.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if (-not $outputRoot.StartsWith($outputPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'PDF output folder resolved outside the repository.' }
if (-not (Test-Path -LiteralPath $docsRoot -PathType Container)) { throw "Built documentation folder is missing: $docsRoot" }
if (-not (Test-Path -LiteralPath $siteIndex -PathType Leaf)) { throw "Built documentation home is missing: $siteIndex" }

function Get-PdfSlug([string]$Text) {
    $plain = [System.Net.WebUtility]::HtmlDecode([regex]::Replace($Text, '<[^>]+>', ' ')).ToLowerInvariant()
    $slug = [regex]::Replace($plain, '[^\p{L}\p{Nd}]+', '-').Trim('-')
    if ([string]::IsNullOrWhiteSpace($slug)) { return 'section' }
    return $slug
}

function Resolve-PdfHref([string]$Href, $Record, $RecordsByPath, [string]$SiteRootPath, [string]$DocsRootPath, [string]$SiteIndexPath, [string]$PublicBase) {
    if ($Href -match '^(?i)(https?:|mailto:|tel:|data:)') { return $Href }
    if ($Href.StartsWith('//', [StringComparison]::Ordinal)) { return 'https:' + $Href }
    try {
        $baseUri = [Uri]::new($Record.HtmlPath)
        $targetUri = [Uri]::new($baseUri, $Href)
    }
    catch {
        $script:UnresolvedLocalLinks.Add($Record.Relative + ' -> ' + $Href) | Out-Null
        return '#home'
    }
    if (-not $targetUri.IsFile) { return $Href }

    $targetPath = [IO.Path]::GetFullPath([Uri]::UnescapeDataString($targetUri.LocalPath))
    if ($targetPath.Equals($SiteIndexPath, [StringComparison]::OrdinalIgnoreCase)) { return '#home' }
    if ([IO.Path]::GetExtension($targetPath).Equals('.md', [StringComparison]::OrdinalIgnoreCase)) {
        $targetPath = [IO.Path]::ChangeExtension($targetPath, '.html')
    }

    if ($RecordsByPath.ContainsKey($targetPath)) {
        $target = $RecordsByPath[$targetPath]
        $fragment = [Uri]::UnescapeDataString($targetUri.Fragment.TrimStart('#'))
        if (-not [string]::IsNullOrWhiteSpace($fragment) -and $target.FragmentMap.ContainsKey($fragment)) {
            return '#' + $target.FragmentMap[$fragment]
        }
        return '#' + $target.Id
    }

    $sitePrefix = $SiteRootPath.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if ($targetPath.StartsWith($sitePrefix, [StringComparison]::OrdinalIgnoreCase)) {
        $relative = $targetPath.Substring($sitePrefix.Length).Replace('\', '/')
        $encoded = [Uri]::EscapeUriString($relative)
        return $PublicBase + $encoded + $targetUri.Fragment
    }

    $script:UnresolvedLocalLinks.Add($Record.Relative + ' -> ' + $Href) | Out-Null
    return '#home'
}

$sourceFiles = @(Get-ChildItem -LiteralPath $sourceDocsRoot -Recurse -File -Filter '*.md' | Where-Object {
    -not $_.FullName.StartsWith($sourceSiteRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)
})
if ($sourceFiles.Count -eq 0) { throw 'No Markdown documentation sources were found.' }

$records = New-Object System.Collections.Generic.List[object]
$recordsByPath = @{}
foreach ($sourceFile in $sourceFiles) {
    $relative = $sourceFile.FullName.Substring($sourceDocsRoot.Length).TrimStart('\', '/')
    $htmlRelative = [IO.Path]::ChangeExtension($relative, '.html')
    $htmlPath = [IO.Path]::GetFullPath((Join-Path $docsRoot $htmlRelative))
    if (-not (Test-Path -LiteralPath $htmlPath -PathType Leaf)) { throw "Generated documentation page is missing for $relative" }

    $html = [IO.File]::ReadAllText($htmlPath, [Text.Encoding]::UTF8)
    $articleMatch = [regex]::Match($html, '<article\b[^>]*>(.*?)</article>', [Text.RegularExpressions.RegexOptions]::Singleline)
    if (-not $articleMatch.Success) { throw "Generated documentation article is missing for $relative" }
    $body = $articleMatch.Groups[1].Value
    $headingMatch = [regex]::Match($body, '<h1\b[^>]*>(.*?)</h1>', [Text.RegularExpressions.RegexOptions]::Singleline)
    $title = if ($headingMatch.Success) {
        [System.Net.WebUtility]::HtmlDecode([regex]::Replace($headingMatch.Groups[1].Value, '<[^>]+>', ' ')).Trim()
    }
    else {
        [IO.Path]::GetFileNameWithoutExtension($relative)
    }
    if ($headingMatch.Success) {
        $body = ([regex]::new('<h1\b[^>]*>.*?</h1>', [Text.RegularExpressions.RegexOptions]::Singleline)).Replace($body, '', 1)
    }

    $relativeUrl = $htmlRelative.Replace('\', '/')
    $id = 'doc-' + (Get-PdfSlug $relativeUrl)
    $categoryDirectory = [IO.Path]::GetDirectoryName($relativeUrl)
    $category = if ([string]::IsNullOrWhiteSpace($categoryDirectory)) { 'Start here' } else { $categoryDirectory.Replace('\', '/') }
    if ($category.StartsWith('wiki/pending', [StringComparison]::OrdinalIgnoreCase)) { $category = 'Prepared wiki content' }
    $record = [pscustomobject]@{
        HtmlPath = $htmlPath
        Relative = $relativeUrl
        Id = $id
        Title = $title
        Category = $category
        Body = $body
        FragmentMap = @{}
    }
    $records.Add($record)
    $recordsByPath[$htmlPath] = $record
}

$script:UnresolvedLocalLinks = New-Object System.Collections.Generic.List[string]
foreach ($record in $records) {
    foreach ($match in [regex]::Matches($record.Body, '\bid="([^"]+)"')) {
        $fragment = $match.Groups[1].Value
        if (-not $record.FragmentMap.ContainsKey($fragment)) { $record.FragmentMap[$fragment] = $record.Id + '--' + $fragment }
    }
    foreach ($match in [regex]::Matches($record.Body, '<h([2-6])\b[^>]*>(.*?)</h\1>', [Text.RegularExpressions.RegexOptions]::Singleline)) {
        $slug = Get-PdfSlug $match.Groups[2].Value
        if (-not $record.FragmentMap.ContainsKey($slug)) { $record.FragmentMap[$slug] = $record.Id + '--' + $slug }
    }

    $record.Body = [regex]::Replace($record.Body, '\bid="([^"]+)"', ('id="' + $record.Id + '--$1"'))
    $currentRecord = $record
    $headingEvaluator = [System.Text.RegularExpressions.MatchEvaluator]{
        param($match)
        $level = $match.Groups[1].Value
        $inner = $match.Groups[2].Value
        $slug = Get-PdfSlug $inner
        $anchor = $currentRecord.FragmentMap[$slug]
        if ([string]::IsNullOrWhiteSpace($anchor)) { $anchor = $currentRecord.Id + '--' + $slug }
        return '<h' + $level + ' id="' + $anchor + '">' + $inner + '</h' + $level + '>'
    }
    $record.Body = [regex]::Replace($record.Body, '<h([2-6])\b[^>]*>(.*?)</h\1>', $headingEvaluator, [Text.RegularExpressions.RegexOptions]::Singleline)

    $linkEvaluator = [System.Text.RegularExpressions.MatchEvaluator]{
        param($match)
        $href = $match.Groups[1].Value
        $updated = Resolve-PdfHref $href $currentRecord $recordsByPath $siteRoot $docsRoot $siteIndex $publicSiteBase
        if ($updated -eq $href) { return $match.Value }
        return 'href="' + [System.Net.WebUtility]::HtmlEncode($updated) + '"'
    }
    $record.Body = [regex]::Replace($record.Body, 'href="([^"]+)"', $linkEvaluator)
}

if ($script:UnresolvedLocalLinks.Count -gt 0) {
    $sample = ($script:UnresolvedLocalLinks | Select-Object -First 5) -join '; '
    throw "Documentation PDF contains unresolved local links: $sample"
}

$siteHomeRecord = $records | Where-Object { $_.Relative -ieq 'README.html' } | Select-Object -First 1
if ($null -eq $siteHomeRecord) { throw 'The documentation home article is missing.' }
$orderedRecords = @($records | Sort-Object Category, Title)
$pageCount = $orderedRecords.Count
$wikiCount = @($orderedRecords | Where-Object { $_.Category -eq 'Prepared wiki content' }).Count

$htmlBuilder = New-Object System.Text.StringBuilder
[void]$htmlBuilder.AppendLine('<!doctype html>')
[void]$htmlBuilder.AppendLine('<html lang="en"><head><meta charset="utf-8">')
[void]$htmlBuilder.AppendLine('<meta name="author" content="Ding-Ding-Projects">')
[void]$htmlBuilder.AppendLine('<meta name="description" content="Complete documentation and prepared wiki content for AWS App Deployer.">')
[void]$htmlBuilder.AppendLine('<title>AWS App Deployer Documentation ' + [System.Net.WebUtility]::HtmlEncode($Version) + '</title>')
[void]$htmlBuilder.AppendLine(@'
<style>
@page { size: 3.75in 6.67in; margin: 16pt 16pt 26pt; @bottom-center { content: counter(page); color: #657184; font-size: 7pt; } }
html, body { margin: 0; padding: 0; color: #17243a; font-family: "Segoe UI", Arial, sans-serif; font-size: 9pt; line-height: 1.36; }
body { background: #fff; }
h1 { font-size: 16pt; line-height: 1.15; color: #14233a; margin: 0 0 12pt; page-break-after: avoid; }
h2 { font-size: 12pt; color: #243c5a; margin: 14pt 0 6pt; page-break-after: avoid; }
h3 { font-size: 10pt; color: #314967; margin: 11pt 0 5pt; page-break-after: avoid; }
h4, h5, h6 { font-size: 9pt; color: #314967; margin: 9pt 0 4pt; page-break-after: avoid; }
p { margin: 0 0 7pt; orphans: 2; widows: 2; }
a { color: #125c91; text-decoration: underline; }
ul, ol { margin: 0 0 8pt 13pt; padding: 0; }
li { margin: 0 0 4pt; }
code, pre { font-family: Consolas, "Courier New", monospace; font-size: 7pt; }
pre { white-space: pre-wrap; overflow-wrap: anywhere; background: #f2f5f8; border: 1px solid #d8e0ea; padding: 6pt; margin: 6pt 0 8pt; page-break-inside: auto; }
blockquote { border-left: 2px solid #e29a38; margin: 8pt 0; padding: 4pt 8pt; color: #43536a; background: #f7f9fc; }
.cover { page-break-after: always; padding-top: 36pt; }
.eyebrow { color: #a65b1b; font-size: 8pt; font-weight: bold; letter-spacing: .7pt; text-transform: uppercase; }
.cover h1 { font-size: 24pt; margin-top: 12pt; }
.cover-note { border-left: 3px solid #e29a38; background: #f3f6fa; padding: 9pt; margin-top: 14pt; }
.toc { page-break-after: always; }
.toc ul { list-style: none; margin-left: 0; }
.toc li { border-bottom: .5px solid #dce3ec; padding: 4pt 0; margin: 0; }
.toc .category { display: block; color: #6b7789; font-size: 7pt; margin-top: 1pt; }
.doc { page-break-before: always; }
.doc-title { font-size: 16pt; border-bottom: 1px solid #e0e6ee; padding-bottom: 7pt; margin-bottom: 12pt; }
.table-scroll { overflow: visible !important; }
table { width: 100%; border-collapse: collapse; font-size: 7pt; margin: 8pt 0 10pt; }
thead { display: none; }
tbody, table, tr { display: block; width: 100%; }
tr { border: 1px solid #d7dee8; border-radius: 5pt; margin: 0 0 7pt; padding: 4pt 6pt; page-break-inside: avoid; }
td, th { display: grid; grid-template-columns: 30% minmax(0, 1fr); gap: 5pt; border: 0; border-bottom: .4px solid #edf0f4; padding: 3pt 0; overflow-wrap: anywhere; word-break: break-word; vertical-align: top; }
.cell-value { display: block; min-width: 0; max-width: 100%; white-space: normal; overflow-wrap: anywhere; word-break: break-word; }
td:last-child { border-bottom: 0; }
td::before { content: attr(data-label); color: #46566d; font-weight: 700; }
.doc-note { color: #687589; font-size: 7.5pt; margin-bottom: 10pt; }
</style>
'@)
[void]$htmlBuilder.AppendLine('</head><body>')
[void]$htmlBuilder.AppendLine('<section id="home" class="cover"><p class="eyebrow">Documentation edition ' + [System.Net.WebUtility]::HtmlEncode($Version) + '</p><h1>AWS App Deployer</h1><p>Container publishing and load-balanced service deployment.</p><p>Source commit: ' + [System.Net.WebUtility]::HtmlEncode($SourceCommit) + '</p><p>Documentation URL: <a href="' + $publicSiteBase + '">' + $publicSiteBase + '</a></p><div class="cover-note"><p>This PDF includes all generated documentation articles and prepared wiki pages in the source tree. The feature status record identifies unfinished requirements; the GitHub Wiki publication state remains documented separately.</p><p><a href="#' + $siteHomeRecord.Id + '">Open the documentation home</a></p></div></section>')
[void]$htmlBuilder.AppendLine('<section id="contents" class="toc"><h1>Contents</h1><ul>')
foreach ($record in $orderedRecords) {
    $title = [System.Net.WebUtility]::HtmlEncode($record.Title)
    $category = [System.Net.WebUtility]::HtmlEncode($record.Category)
    [void]$htmlBuilder.AppendLine('<li><a href="#' + $record.Id + '">' + $title + '</a><span class="category">' + $category + '</span></li>')
}
[void]$htmlBuilder.AppendLine('</ul></section>')
foreach ($record in $orderedRecords) {
    $title = [System.Net.WebUtility]::HtmlEncode($record.Title)
    [void]$htmlBuilder.AppendLine('<section id="' + $record.Id + '" class="doc"><h1 class="doc-title">' + $title + '</h1><p class="doc-note">' + [System.Net.WebUtility]::HtmlEncode($record.Category) + '</p>' + $record.Body + '</section>')
}
[void]$htmlBuilder.AppendLine(@'
<script>
document.querySelectorAll("table").forEach(function(table) {
  var headers = Array.prototype.map.call(table.querySelectorAll("thead th"), function(cell) { return cell.textContent.trim(); });
  table.querySelectorAll("tbody tr").forEach(function(row) {
    row.querySelectorAll("td").forEach(function(cell, index) {
      cell.setAttribute("data-label", headers[index] || "Value");
      var value = document.createElement("div");
      value.className = "cell-value";
      while (cell.firstChild) value.appendChild(cell.firstChild);
      cell.appendChild(value);
    });
  });
});
</script></body></html>
'@)

$pdfTempRoot = Join-Path $root ('tmp\pdfs\run-' + [guid]::NewGuid().ToString('N'))
$pdfTempPrefix = [IO.Path]::GetFullPath((Join-Path $root 'tmp\pdfs')).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
$resolvedTemp = [IO.Path]::GetFullPath($pdfTempRoot)
if (-not $resolvedTemp.StartsWith($pdfTempPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'PDF temporary folder resolved outside tmp/pdfs.' }
New-Item -ItemType Directory -Force -Path $resolvedTemp | Out-Null
$bundlePath = Join-Path $resolvedTemp 'documentation.html'
$temporaryPdf = Join-Path $resolvedTemp ("AwsAppDeployer-Documentation-$Version.pdf")
[System.IO.File]::WriteAllText($bundlePath,$htmlBuilder.ToString(),[System.Text.UTF8Encoding]::new($false))

$edgeCommand = Get-Command msedge.exe -ErrorAction SilentlyContinue
$edgePath = if ($edgeCommand) { $edgeCommand.Source } else { Join-Path ${env:ProgramFiles(x86)} 'Microsoft\Edge\Application\msedge.exe' }
if (-not (Test-Path -LiteralPath $edgePath -PathType Leaf)) { throw 'Microsoft Edge is unavailable for the documentation PDF build.' }
$outputDirectory = Join-Path $root 'output\pdf'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$finalPdf = Join-Path $outputDirectory "AwsAppDeployer-Documentation-$Version.pdf"
$htmlUri = ([Uri]::new([IO.Path]::GetFullPath($bundlePath))).AbsoluteUri
$arguments = '--headless=new --disable-gpu --no-first-run --no-default-browser-check --disable-extensions --disable-background-networking --no-pdf-header-footer --virtual-time-budget=10000 --user-data-dir="' + (Join-Path $resolvedTemp 'edge-profile') + '" --print-to-pdf="' + $temporaryPdf + '" "' + $htmlUri + '"'
$startInfo = New-Object System.Diagnostics.ProcessStartInfo
$startInfo.FileName = $edgePath
$startInfo.Arguments = $arguments
$startInfo.WorkingDirectory = $resolvedTemp
$startInfo.UseShellExecute = $false
$startInfo.CreateNoWindow = $true
$process = [System.Diagnostics.Process]::Start($startInfo)
if ($null -eq $process) { throw 'Microsoft Edge did not start for the documentation PDF build.' }
try {
    if (-not $process.WaitForExit(300000)) {
        try { $process.Kill() } catch { }
        throw 'Microsoft Edge exceeded the 5-minute PDF build limit.'
    }
    $edgeExitCode = $process.ExitCode
}
finally {
    $process.Dispose()
}
if ($edgeExitCode -ne 0) { throw "Microsoft Edge PDF build exited with code $edgeExitCode." }
if (-not (Test-Path -LiteralPath $temporaryPdf -PathType Leaf)) { throw 'Microsoft Edge returned without producing a PDF.' }
$pdfFile = Get-Item -LiteralPath $temporaryPdf
if ($pdfFile.Length -lt 10240) { throw 'The documentation PDF is unexpectedly small.' }
$signature = [byte[]]::new(4)
$pdfStream = [IO.File]::OpenRead($temporaryPdf)
try { [void]$pdfStream.Read($signature,0,4) } finally { $pdfStream.Dispose() }
if ([Text.Encoding]::ASCII.GetString($signature) -ne '%PDF') { throw 'The documentation file does not have a PDF header.' }
Copy-Item -LiteralPath $temporaryPdf -Destination $finalPdf -Force
$pdfHash = Get-Sha256Hex $finalPdf
Write-Output "Documentation PDF created for version $Version and source $SourceCommit. Articles=$pageCount. Prepared wiki pages=$wikiCount. Size=$((Get-Item -LiteralPath $finalPdf).Length) bytes. SHA-256=$pdfHash. Path=output/pdf/AwsAppDeployer-Documentation-$Version.pdf."
Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
