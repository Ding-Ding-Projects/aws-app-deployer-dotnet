$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'docs\site'
$output = Join-Path $root '_site'
$articleTemplatePath = Join-Path $source 'article-template.html'
if (-not (Test-Path -LiteralPath $source -PathType Container)) { throw "Documentation source folder not found: $source" }
if (-not (Test-Path -LiteralPath $articleTemplatePath -PathType Leaf)) { throw "Article template not found: $articleTemplatePath" }
New-Item -ItemType Directory -Force -Path $output | Out-Null
$resolvedOutput = [IO.Path]::GetFullPath($output)
$resolvedRepository = [IO.Path]::GetFullPath($root).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if (-not $resolvedOutput.StartsWith($resolvedRepository, [StringComparison]::OrdinalIgnoreCase)) { throw "Generated site path is outside the repository: $resolvedOutput" }
$staleTemplate = Join-Path $resolvedOutput 'article-template.html'
if (Test-Path -LiteralPath $staleTemplate -PathType Leaf) {
    $resolvedTemplate = [IO.Path]::GetFullPath($staleTemplate)
    if (-not $resolvedTemplate.StartsWith($resolvedOutput + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw "Refusing to remove a path outside the generated site: $resolvedTemplate" }
    Remove-Item -LiteralPath $resolvedTemplate -Force
}
foreach ($sourceItem in (Get-ChildItem -LiteralPath $source -Force)) {
    if ($sourceItem.Name -eq 'article-template.html') { continue }
    Copy-Item -LiteralPath $sourceItem.FullName -Destination $resolvedOutput -Recurse -Force
}
$null = New-Item -ItemType File -Force -Path (Join-Path $output '.nojekyll')
$docsOutput = Join-Path $output 'docs'
New-Item -ItemType Directory -Force -Path $docsOutput | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'docs\README.md') -Destination (Join-Path $docsOutput 'README.md') -Force
foreach ($section in @('api', 'deployment', 'security', 'completeness', 'features', 'wiki')) {
    $sourceSection = Join-Path $root "docs\$section"
    if (Test-Path -LiteralPath $sourceSection -PathType Container) {
        $sectionOutput = Join-Path $docsOutput $section
        New-Item -ItemType Directory -Force -Path $sectionOutput | Out-Null
        Copy-Item -Path (Join-Path $sourceSection '*') -Destination $sectionOutput -Recurse -Force
    }
}
$template = Get-Content -LiteralPath $articleTemplatePath -Encoding utf8 -Raw
$codeTick = [string][char]96
$codePattern = [regex]::Escape($codeTick) + '([^' + [regex]::Escape($codeTick) + ']+)' + [regex]::Escape($codeTick)

function Convert-InlineMarkdown([string]$text) {
    $value = [System.Net.WebUtility]::HtmlEncode($text)
    $value = [regex]::Replace($value, '\[([^\]]+)\]\(([^)]+)\)', {
        param($match)
        $label = $match.Groups[1].Value
        $url = $match.Groups[2].Value -replace '\.md(?=#[^" ]*$|$)', '.html'
        if ($url -notmatch '^(?:https?://|\.\.?/|#)') { return $label }
        return '<a href="' + $url + '">' + $label + '</a>'
    })
    $value = [regex]::Replace($value, '\*\*(.+?)\*\*', '<strong>$1</strong>')
    $value = [regex]::Replace($value, $codePattern, '<code>$1</code>')
    return $value
}

function Convert-MarkdownToHtml([string]$markdown) {
    $html = [System.Collections.Generic.List[string]]::new()
    $tableOpen = $false
    $tableBody = $false
    $listOpen = $false
    foreach ($line in ($markdown -split "`r?`n")) {
        if ($line.StartsWith('|')) {
            if (-not $tableOpen) {
                $html.Add('<div class="table-scroll"><table><thead>')
                $tableOpen = $true
            }
            $cells = @($line.Trim('|').Split('|') | ForEach-Object { $_.Trim() })
            if ($cells.Count -gt 0 -and ($cells | Where-Object { $_ -notmatch '^:?-{3,}:?$' }).Count -eq 0) {
                $html.Add('</thead><tbody>')
                $tableBody = $true
                continue
            }
            $tag = if ($tableBody) { 'td' } else { 'th' }
            $rowId = ''
            if ($tableBody -and $cells.Count -gt 0 -and $cells[0] -match '^REQ-[0-9]{3}$') { $rowId = ' id="' + $cells[0].ToLowerInvariant() + '"' }
            $html.Add('<tr' + $rowId + '>')
            foreach ($cell in $cells) { $html.Add('<' + $tag + '>' + (Convert-InlineMarkdown $cell) + '</' + $tag + '>') }
            $html.Add('</tr>')
            continue
        }
        if ($tableOpen) { $html.Add('</tbody></table></div>'); $tableOpen = $false; $tableBody = $false }
        if ([string]::IsNullOrWhiteSpace($line)) {
            if ($listOpen) { $html.Add('</ul>'); $listOpen = $false }
            continue
        }
        if ($line.StartsWith('- ')) {
            if (-not $listOpen) { $html.Add('<ul>'); $listOpen = $true }
            $html.Add('<li>' + (Convert-InlineMarkdown $line.Substring(2)) + '</li>')
            continue
        }
        if ($listOpen) { $html.Add('</ul>'); $listOpen = $false }
        if ($line.StartsWith('### ')) { $html.Add('<h3>' + (Convert-InlineMarkdown $line.Substring(4)) + '</h3>'); continue }
        if ($line.StartsWith('## ')) { $html.Add('<h2>' + (Convert-InlineMarkdown $line.Substring(3)) + '</h2>'); continue }
        if ($line.StartsWith('# ')) { $html.Add('<h1>' + (Convert-InlineMarkdown $line.Substring(2)) + '</h1>'); continue }
        if ($line -match '^\*\*([^*]+):\*\*') { $html.Add('<p>' + (Convert-InlineMarkdown $line) + '</p>'); continue }
        $html.Add('<p>' + (Convert-InlineMarkdown $line) + '</p>')
    }
    if ($tableOpen) { $html.Add('</tbody></table></div>') }
    if ($listOpen) { $html.Add('</ul>') }
    return ($html -join [Environment]::NewLine)
}

$articleSources = Get-ChildItem -LiteralPath $docsOutput -Recurse -File -Filter '*.md'
foreach ($articleSource in $articleSources) {
    $relative = $articleSource.FullName.Substring($docsOutput.Length).TrimStart('\','/')
    $relativeHtml = [IO.Path]::ChangeExtension($relative, '.html')
    $htmlPath = Join-Path $docsOutput $relativeHtml
    $directory = [IO.Path]::GetDirectoryName($relativeHtml).Replace('\','/')
    if ([string]::IsNullOrEmpty($directory)) { $depth = 1 }
    else { $depth = 1 + $directory.Split('/').Count }
    $prefix = '../' * $depth
    $markdown = Get-Content -LiteralPath $articleSource.FullName -Encoding utf8 -Raw
    $titleMatch = [regex]::Match($markdown, '(?m)^# (.+)$')
    $title = if ($titleMatch.Success) { [System.Net.WebUtility]::HtmlEncode($titleMatch.Groups[1].Value.Trim()) } else { 'Documentation' }
    $body = Convert-MarkdownToHtml $markdown
    $page = $template.Replace('@@PREFIX@@', $prefix).Replace('@@TITLE@@', $title).Replace('@@CONTENT@@', $body)
    New-Item -ItemType Directory -Force -Path ([IO.Path]::GetDirectoryName($htmlPath)) | Out-Null
    Set-Content -LiteralPath $htmlPath -Value $page -Encoding utf8
}
Write-Output "Static documentation assembled at $output"
