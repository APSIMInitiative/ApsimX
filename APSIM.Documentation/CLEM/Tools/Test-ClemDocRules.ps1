param(
	[Parameter(Mandatory = $false)]
	[string]$TargetFolder = "Models/CLEM/Activities",

	[Parameter(Mandatory = $false)]
	[string[]]$ExcludeFolders = @(),

	[Parameter(Mandatory = $false)]
	[string]$RepoRoot = (Resolve-Path ".").Path,

	[Parameter(Mandatory = $false)]
	[switch]$ListDetails,

	[Parameter(Mandatory = $false)]
	[switch]$WriteLineDetails,

	[Parameter(Mandatory = $false)]
	[string]$LogFile,

	[Parameter(Mandatory = $false)]
	[string]$AdvisoryLogFile,

	[Parameter(Mandatory = $false)]
	[int]$MaxIssues = 0
)

if ([string]::IsNullOrWhiteSpace($LogFile)) {
	$LogFile = "APSIM.Documentation/CLEM/Tools/last-doc-audit.log"
}

if ([string]::IsNullOrWhiteSpace($AdvisoryLogFile)) {
	$AdvisoryLogFile = "APSIM.Documentation/CLEM/Tools/last-doc-advisory.log"
}

function Split-TopLevelParameters {
	param([string]$parameterList)

	$result = [System.Collections.Generic.List[string]]::new()
	if ([string]::IsNullOrWhiteSpace($parameterList)) {
		return $result
	}

	$buffer = New-Object System.Text.StringBuilder
	$roundDepth = 0
	$angleDepth = 0
	$squareDepth = 0

	for ($i = 0; $i -lt $parameterList.Length; $i++) {
		$ch = $parameterList[$i]
		switch ($ch) {
			'(' { $roundDepth++ }
			')' { if ($roundDepth -gt 0) { $roundDepth-- } }
			'<' { $angleDepth++ }
			'>' { if ($angleDepth -gt 0) { $angleDepth-- } }
			'[' { $squareDepth++ }
			']' { if ($squareDepth -gt 0) { $squareDepth-- } }
		}
		if ($ch -eq ',' -and $roundDepth -eq 0 -and $angleDepth -eq 0 -and $squareDepth -eq 0) {
			$text = $buffer.ToString().Trim()
			if ($text -ne '') {
				$result.Add($text)
			}
			$buffer.Clear() | Out-Null
			continue
		}

		$null = $buffer.Append($ch)
	}

	$tail = $buffer.ToString().Trim()
	if ($tail -ne '') {
		$result.Add($tail)
	}

	return $result
}

function Get-SummaryTextFromDocBlock {
	param([string]$docBlock)

	if ($docBlock -match '<summary>\s*(?<s>.*?)\s*</summary>') {
		return $matches['s'].Trim()
	}

	if ($docBlock -match '<summary>(?<body>[\s\S]*?)</summary>') {
		$rawBody = $matches['body']
		$summaryParts = [System.Collections.Generic.List[string]]::new()
		foreach ($rawLine in ($rawBody -split "`n")) {
			if ($rawLine -match '^\s*///\s+(?!<)(?<txt>.+)$') {
				$summaryParts.Add($matches['txt'].Trim())
			}
		}
		return ($summaryParts -join ' ').Trim()
	}

	return ''
}

$fullTarget = Join-Path $RepoRoot $TargetFolder
if (-not (Test-Path $fullTarget)) {
	throw "Target folder not found: $fullTarget"
}

$files = Get-ChildItem -Path $fullTarget -Filter '*.cs' -File -Recurse

if ($ExcludeFolders -and $ExcludeFolders.Count -gt 0) {
	$repoRootPath = (Resolve-Path $RepoRoot).Path.TrimEnd([System.IO.Path]::DirectorySeparatorChar)
	$repoRootPrefix = $repoRootPath + [System.IO.Path]::DirectorySeparatorChar
	$normalizedExcludes = [System.Collections.Generic.List[string]]::new()

	foreach ($excludeFolder in $ExcludeFolders) {
		if ([string]::IsNullOrWhiteSpace($excludeFolder)) {
			continue
		}

		$candidate = $excludeFolder.Replace('/', [System.IO.Path]::DirectorySeparatorChar).Trim()
		if ([System.IO.Path]::IsPathRooted($candidate)) {
			$candidate = $candidate.TrimEnd([System.IO.Path]::DirectorySeparatorChar)
			if ($candidate.StartsWith($repoRootPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
				$candidate = $candidate.Substring($repoRootPrefix.Length)
			}
		}

		$candidate = $candidate.TrimStart('.', [System.IO.Path]::DirectorySeparatorChar).TrimEnd([System.IO.Path]::DirectorySeparatorChar)
		if ($candidate -ne '') {
			$normalizedExcludes.Add($candidate + [System.IO.Path]::DirectorySeparatorChar)
		}
	}

	if ($normalizedExcludes.Count -gt 0) {
		$files = $files | Where-Object {
			$relativePath = $_.FullName.Replace($repoRootPrefix, '')
			$normalizedRelativePath = $relativePath.Replace('/', [System.IO.Path]::DirectorySeparatorChar)
			$exclude = $false
			foreach ($prefix in $normalizedExcludes) {
				if ($normalizedRelativePath.StartsWith($prefix, [System.StringComparison]::OrdinalIgnoreCase)) {
					$exclude = $true
					break
				}
			}
			return (-not $exclude)
		}
	}
}

$all = $files.FullName

$outputLines = [System.Collections.Generic.List[string]]::new()
function Add-OutputLine([string]$line) {
	$outputLines.Add($line)
	Write-Output $line
}

function Add-LogOnlyLine([string]$line) {
	$outputLines.Add($line)
}

function Write-GroupedIssueDetails([switch]$EmitToConsole) {
	$writeLine = if ($EmitToConsole) { ${function:Add-OutputLine} } else { ${function:Add-LogOnlyLine} }

	& $writeLine ""
	& $writeLine "Issue line details:"

	$detailMap = [ordered]@{}
	$detailMap['Event summary uses generic subscribed-event phrase'] = Get-MatchDetails '///\s*<summary>An event handler responding to the subscribed event to'
	$detailMap['Legacy method phrasing (Method to / A method to)'] = Get-MatchDetails '///\s*(Method to|A method to)'
	$detailMap['Empty param tags'] = Get-MatchDetails '^\s*///\s*<param\s+name="[^"]+">\s*</param>\s*$'
	$detailMap['Empty returns tags'] = Get-MatchDetails '///\s*<returns>\s*</returns>'
	$detailMap['Single-line summary missing punctuation'] = Get-MatchDetails '///\s*<summary>[^<]+(?<![\.!\?:])</summary>'
	$detailMap['Trailing punctuation after XML doc tags'] = Get-MatchDetails '^\s*///\s*</?[^>]+>\.\s*$|^\s*///\s*<[^>]+>.*</[^>]+>\.\s*$'
	$detailMap['Doc text not starting with capital letter'] = Get-MatchDetails '^\s*///\s*<(summary|remarks|param|returns|value|exception|para)\b[^>]*>\s*[a-z]' -CaseSensitive
	$detailMap['Property summary uses non-compliant bool phrasing'] = Get-MatchDetails '^\s*///\s*Does\s+.+\.$'
	$detailMap['Property summaries not starting with Gets/Gets or sets'] = $propertySummaryPrefixIssueDetails
	$detailMap['Bool/enum property summaries missing "a value specifying" wording'] = $propertyValueSpecifyingIssueDetails
	$detailMap['Non-bool/enum property summaries missing article after Gets/Gets or sets'] = $propertyArticleAfterGetsIssueDetails
	$legacyConstructorSummaryDetails = Get-MatchDetails '(?i)^\s*///\s*(?:<summary>\s*)?(?:Default constructor(?: with parameters)?|Constructor(?:\s+to\b)?|This is the constructor)\.?\s*(?:</summary>)?\s*$'
	$detailMap['Constructor summary uses non-compliant wording'] = @($constructorSummaryIssueDetails) + @($legacyConstructorSummaryDetails)
	$detailMap['Non-void methods with No return value text'] = Get-MatchDetails '^\s*///\s*<returns>\s*No return value\.\s*</returns>'
	$detailMap['Doc terminal text lines missing punctuation'] = $docTerminalPunctuationIssueDetails
	$detailMap['Bool methods with non-compliant returns text'] = $boolReturnIssueDetails
	$detailMap['Method summaries not starting with third-person singular verb'] = $methodSummaryVerbIssueDetails
	$detailMap['Doc uses timestep/time-step wording'] = $timeStepWordingIssueDetails
	$detailMap['Class summaries not starting with approved first word'] = $classSummaryFirstWordIssueDetails
	$detailMap['Interface summaries not starting with required contract wording'] = $interfaceSummaryContractIssueDetails
	$detailMap['Types missing summary tags'] = $missingTypeSummaryIssueDetails
	$detailMap['Methods missing summary tags'] = $missingMethodSummaryIssueDetails
	$detailMap['Properties missing summary tags'] = $missingPropertySummaryIssueDetails
	$detailMap['Private declarations missing summary tags'] = $missingPrivateFieldSummaryIssueDetails
$detailMap['Declarations missing blank line below entry'] = $missingPrivateDeclarationSpacingIssueDetails
	$detailMap['Methods missing param tags'] = $missingParamTagIssueDetails
	$detailMap['Methods with orphaned param tags'] = $orphanedParamTagIssueDetails
	$detailMap['Non-void methods missing returns tags'] = $missingReturnsTagIssueDetails

	foreach ($key in $detailMap.Keys) {
		$details = @($detailMap[$key])
		if ($details.Count -eq 0) {
			continue
		}
		$originalCount = $details.Count

		& $writeLine ""
		& $writeLine ("[{0}]" -f $key)
		if ($MaxIssues -gt 0) {
			$details = $details | Select-Object -First $MaxIssues
		}
		if ($MaxIssues -gt 0 -and $originalCount -gt $MaxIssues) {
			& $writeLine ("Truncated to first {0} of {1} entries due to MaxIssues." -f $MaxIssues, $originalCount)
		}
		$details | ForEach-Object { & $writeLine $_ }
	}
}

function Count-Matches([string]$pattern, [switch]$CaseSensitive) {
	$params = @{
		Path = $all
		Pattern = $pattern
		AllMatches = $true
	}
	if ($CaseSensitive) {
		$params['CaseSensitive'] = $true
	}
	return (Select-String @params | Measure-Object).Count
}

function Get-MatchDetails([string]$pattern, [switch]$CaseSensitive) {
	$params = @{
		Path = $all
		Pattern = $pattern
	}
	if ($CaseSensitive) {
		$params['CaseSensitive'] = $true
	}

	return Select-String @params | ForEach-Object {
		"{0}:{1}:{2}" -f $_.Path.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ""), $_.LineNumber, $_.Line.Trim()
	}
}

$report = [ordered]@{}
$report['Files scanned'] = $files.Count
$report['Event summary uses generic subscribed-event phrase'] = Count-Matches '///\s*<summary>An event handler responding to the subscribed event to'
$report['Legacy method phrasing (Method to / A method to)'] = Count-Matches '///\s*(Method to|A method to)'
$report['Empty param tags'] = Count-Matches '^\s*///\s*<param\s+name="[^"]+">\s*</param>\s*$'
$report['Empty returns tags'] = Count-Matches '///\s*<returns>\s*</returns>'
$report['Single-line summary missing punctuation'] = Count-Matches '///\s*<summary>[^<]+(?<![\.!\?:])</summary>'
$report['Trailing punctuation after XML doc tags'] = Count-Matches '^\s*///\s*</?[^>]+>\.\s*$|^\s*///\s*<[^>]+>.*</[^>]+>\.\s*$'
$report['Doc text not starting with capital letter'] = Count-Matches '^\s*///\s*<(summary|remarks|param|returns|value|exception|para)\b[^>]*>\s*[a-z]' -CaseSensitive
$report['Property summary uses non-compliant bool phrasing'] = Count-Matches '^\s*///\s*Does\s+.+\.$'
$report['Property summaries not starting with Gets/Gets or sets'] = 0
$report['Bool/enum property summaries missing "a value specifying" wording'] = 0
$report['Non-bool/enum property summaries missing article after Gets/Gets or sets'] = 0
$report['Constructor summary uses non-compliant wording'] = Count-Matches '(?i)^\s*///\s*(?:<summary>\s*)?(?:Default constructor(?: with parameters)?|Constructor(?:\s+to\b)?|This is the constructor)\.?\s*(?:</summary>)?\s*$'
$report['Non-void methods with No return value text'] = Count-Matches '^\s*///\s*<returns>\s*No return value\.\s*</returns>'
$report['Generic returns text used'] = Count-Matches '^\s*///\s*<returns>\s*Provides\s+the\s+<see\s+cref="[^"]+"\s*/>\s+value\.\s*</returns>\s*$|^\s*///\s*<returns>\s*Provides\s+the\s+<see\s+cref="[^"]+">[^<]*</see>\s+value\.\s*</returns>\s*$|^\s*///\s*<returns>\s*Provides\s+the\s+resulting\s+value\.\s*</returns>\s*$'
$report['Bool methods with non-compliant returns text'] = 0
$report['Method summaries not starting with third-person singular verb'] = 0
$report['Doc uses timestep/time-step wording'] = 0
$report['Class summaries not starting with approved first word'] = 0
$report['Interface summaries not starting with required contract wording'] = 0
$report['Types missing summary tags'] = 0
$report['Methods missing summary tags'] = 0
$report['Properties missing summary tags'] = 0
$report['Private declarations missing summary tags'] = 0
$report['Declarations missing blank line below entry'] = 0
$report['Methods missing param tags'] = 0
$report['Methods with orphaned param tags'] = 0
$report['Non-void methods missing returns tags'] = 0

$docTerminalPunctuationIssues = 0
$docTerminalPunctuationIssueDetails = [System.Collections.Generic.List[string]]::new()
$timeStepWordingIssues = 0
$timeStepWordingIssueDetails = [System.Collections.Generic.List[string]]::new()
$missingParamTagIssues = 0
$missingParamTagIssueDetails = [System.Collections.Generic.List[string]]::new()
$orphanedParamTagIssues = 0
$orphanedParamTagIssueDetails = [System.Collections.Generic.List[string]]::new()
$missingReturnsTagIssues = 0
$missingReturnsTagIssueDetails = [System.Collections.Generic.List[string]]::new()
$missingTypeSummaryIssues = 0
$missingTypeSummaryIssueDetails = [System.Collections.Generic.List[string]]::new()
$missingMethodSummaryIssues = 0
$missingMethodSummaryIssueDetails = [System.Collections.Generic.List[string]]::new()
$missingPropertySummaryIssues = 0
$missingPropertySummaryIssueDetails = [System.Collections.Generic.List[string]]::new()
$missingPrivateFieldSummaryIssues = 0
$missingPrivateFieldSummaryIssueDetails = [System.Collections.Generic.List[string]]::new()
$missingPrivateDeclarationSpacingIssues = 0
$missingPrivateDeclarationSpacingIssueDetails = [System.Collections.Generic.List[string]]::new()
$methodSummaryVerbIssues = 0
$methodSummaryVerbIssueDetails = [System.Collections.Generic.List[string]]::new()
$propertySummaryPrefixIssues = 0
$propertySummaryPrefixIssueDetails = [System.Collections.Generic.List[string]]::new()
$propertyValueSpecifyingIssues = 0
$propertyValueSpecifyingIssueDetails = [System.Collections.Generic.List[string]]::new()
$propertyArticleAfterGetsIssues = 0
$propertyArticleAfterGetsIssueDetails = [System.Collections.Generic.List[string]]::new()
$classSummaryFirstWordIssues = 0
$classSummaryFirstWordIssueDetails = [System.Collections.Generic.List[string]]::new()
$interfaceSummaryContractIssues = 0
$interfaceSummaryContractIssueDetails = [System.Collections.Generic.List[string]]::new()
$constructorSummaryIssues = 0
$constructorSummaryIssueDetails = [System.Collections.Generic.List[string]]::new()
$typeConstructorDocIssues = 0
$typeConstructorDocIssueDetails = [System.Collections.Generic.List[string]]::new()

$enumTypeNames = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
$clemRoot = Join-Path $RepoRoot 'Models/CLEM'
if (Test-Path $clemRoot) {
	$clemFiles = Get-ChildItem -Path $clemRoot -Filter '*.cs' -File -Recurse
	foreach ($clemFile in $clemFiles) {
		$clemLines = [System.IO.File]::ReadAllLines($clemFile.FullName)
		foreach ($enumLine in $clemLines) {
			if ($enumLine -match '^\s*(public|protected|internal|private)?\s*enum\s+(?<name>[A-Za-z_]\w*)\b') {
				$null = $enumTypeNames.Add($matches['name'])
			}
		}
	}
}

function Has-SummaryDocAbove {
	param(
		[string[]]$lines,
		[int]$lineIndex
	)

	$docLines = [System.Collections.Generic.List[string]]::new()
	for ($j = $lineIndex - 1; $j -ge 0; $j--) {
		$trimmed = $lines[$j].Trim()

		if ($trimmed -eq '') {
			if ($docLines.Count -gt 0) {
				break
			}
			continue
		}

		if ($trimmed -match '^\[.*\]$') {
			continue
		}

		if ($trimmed -match '^///') {
			$docLines.Insert(0, $lines[$j])
			continue
		}

		break
	}

	if ($docLines.Count -eq 0) {
		return $false
	}

	$docBlock = ($docLines -join "`n")
	$hasInheritdoc = $docBlock -match '<inheritdoc\s*/>' -or $docBlock -match '<inheritdoc\b[^>]*>'
	$hasSummary = $docBlock -match '<summary>'

		if ($hasSummary -and $docBlock -match '(?is)<remarks>\s*Constructor\.?\s*</remarks>') {
			$typeConstructorDocIssues++
			$typeConstructorDocIssueDetails.Add(("{0}:{1}:Type '{2}' documentation should not use constructor placeholder remarks. Document primary constructor parameters with <param> tags on the type instead." -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), ($i + 1), $typeName))
		}

		if ($hasSummary -and $docBlock -match '<returns>') {
			$typeConstructorDocIssues++
			$typeConstructorDocIssueDetails.Add(("{0}:{1}:Type '{2}' documentation should not contain <returns> tags. Remove <returns> from type-level documentation." -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), ($i + 1), $typeName))
		}
	return ($hasInheritdoc -or $hasSummary)
}

function Is-MemberDeclarationLine {
	param(
		[string]$line
	)

	if ($line -notmatch '^\s*(public|protected|internal|private)\s+') {
		return $false
	}

	if ($line -match '^\s*(public|protected|internal|private)\s+(set|get|init)\b') {
		return $false
	}

	if ($line -match '^\s*(public|protected|internal|private)\s+(if|for|foreach|while|switch|catch|lock|return|throw|using)\b') {
		return $false
	}

	if ($line -match '^\s*(public|protected|internal|private)\s+namespace\b') {
		return $false
	}

	return $true
}

function Get-DeclarationEndLine {
	param(
		[string[]]$lines,
		[int]$startIndex
	)

	$startLine = $lines[$startIndex]
	if ($startLine -match '=>\s*.+;\s*$' -or $startLine -match ';\s*$') {
		return $startIndex
	}

	$braceDepth = 0
	$started = $false
	for ($k = $startIndex; $k -lt $lines.Length; $k++) {
		$line = $lines[$k]
		$openCount = ([regex]::Matches($line, '\{')).Count
		$closeCount = ([regex]::Matches($line, '\}')).Count
		if ($openCount -gt 0) {
			$started = $true
		}
		$braceDepth += $openCount
		$braceDepth -= $closeCount

		if ($started -and $braceDepth -le 0) {
			return $k
		}
	}

	return $startIndex
}

foreach ($file in $files) {
	$lines = [System.IO.File]::ReadAllLines($file.FullName)

	for ($i = 0; $i -lt $lines.Length; $i++) {
		$methodSignature = $lines[$i]
		$signatureEndLine = $i

		if ($methodSignature -match '^\s*(public|protected|internal|private)\s+' -and $methodSignature.Contains('(') -and $methodSignature -notmatch '\)\s*(?:\{.*\}|\{|=>\s*.*;|;|:)\s*$') {
			for ($join = $i + 1; $join -lt [Math]::Min($lines.Length, $i + 12); $join++) {
				$methodSignature = "$methodSignature $($lines[$join].Trim())"
				if ($lines[$join] -match '^\s*\{\s*$' -and $methodSignature -match '\)\s*\{\s*$') {
					$signatureEndLine = $join
					break
				}
				if ($lines[$join] -match '\)\s*(?:\{.*\}|\{|=>\s*.*;|;|:)\s*$') {
					$signatureEndLine = $join
					break
				}
			}
		}

		if ($methodSignature -match '^\s*(public|protected|internal|private)\s+(?<mods>(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|new\s+|async\s+|extern\s+|unsafe\s+|partial\s+)*)?(?<rtype>[A-Za-z_][\w\.<>,\[\]\?\s]*)\s+(?<name>[A-Za-z_]\w*)\s*\((?<params>.*)\)\s*(?:\{.*\}|\{|=>\s*.*;|;)\s*$') {
			$methodName = $matches['name']
			$returnType = $matches['rtype'].Trim()
			$paramsSig = $matches['params']

			if ($returnType -in @('class', 'struct', 'interface', 'enum', 'record', 'delegate')) {
				continue
			}

			if ($methodName -eq $returnType) {
				continue
			}

			if ($methodName -in @('if', 'for', 'foreach', 'while', 'switch', 'catch', 'lock', 'using', 'return')) {
				continue
			}

			if ($lines[$i] -match '^\s*private\s+\w+\s+\w+\s*=>') {
				continue
			}

			$paramNames = [System.Collections.Generic.List[string]]::new()
			if (-not [string]::IsNullOrWhiteSpace($paramsSig)) {
				$parts = Split-TopLevelParameters -parameterList $paramsSig
				foreach ($part in $parts) {
					$p = $part.Trim()
					if ($p -eq '') { continue }
					$p = $p -replace '=.*$', ''
					if ($p -match '(?<n>[A-Za-z_]\w*)\s*$') {
						$pn = $matches['n']
						if ($pn -ne 'this') {
							$null = $paramNames.Add($pn)
						}
					}
				}
			}

			$docLines = [System.Collections.Generic.List[string]]::new()
			for ($j = $i - 1; $j -ge 0; $j--) {
				$trimmed = $lines[$j].Trim()

				if ($trimmed -eq '') {
					if ($docLines.Count -gt 0) {
						break
					}
					continue
				}

				if ($trimmed -match '^\[.*\]$') {
					continue
				}

				if ($trimmed -match '^///') {
					$docLines.Insert(0, $lines[$j])
					continue
				}

				break
			}

			$docBlock = ($docLines -join "`n")
			$hasInheritdoc = $docBlock -match '<inheritdoc\s*/>' -or $docBlock -match '<inheritdoc\b[^>]*>'
			$hasSummary = $docBlock -match '<summary>'

			if (-not $hasInheritdoc -and -not $hasSummary) {
				$missingMethodSummaryIssues++
				$missingMethodSummaryIssueDetails.Add(("{0}:{1}:Method '{2}' is missing a <summary> tag." -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), ($i + 1), $methodName))
			}

			if ($hasInheritdoc) {
				continue
			}

			if ($hasSummary) {
				$summaryText = ''
				$summaryStartIdx = -1
				for ($s = 0; $s -lt $docLines.Count; $s++) {
					if ($docLines[$s] -match '^\s*///\s*<summary>') {
						$summaryStartIdx = $s
						break
					}
				}

				if ($summaryStartIdx -ge 0) {
					if ($docLines[$summaryStartIdx] -match '^\s*///\s*<summary>(?<txt>.*?)</summary>\s*$') {
						$summaryText = $matches['txt'].Trim()
					}
					else {
						$summaryEndIdx = -1
						for ($s = $summaryStartIdx + 1; $s -lt $docLines.Count; $s++) {
							if ($docLines[$s] -match '^\s*///\s*</summary>') {
								$summaryEndIdx = $s
								break
							}
						}

						if ($summaryEndIdx -gt $summaryStartIdx) {
							$content = @()
							for ($s = $summaryStartIdx + 1; $s -lt $summaryEndIdx; $s++) {
								if ($docLines[$s] -match '^\s*///\s+(?!<)(?<txt>.+)$') {
									$content += $matches['txt'].Trim()
								}
							}
							$summaryText = ($content -join ' ').Trim()
						}
					}
				}

				if (-not [string]::IsNullOrWhiteSpace($summaryText) -and $summaryText -notmatch '^An event handler responding to <c>') {
					$firstWordMatch = [regex]::Match($summaryText, '^\s*(?<w>[A-Za-z]+)\b')
					if ($firstWordMatch.Success) {
						$firstWord = $firstWordMatch.Groups['w'].Value
						$isThirdPersonSingular = $firstWord -match '^(Is|Has|Does)$' -or $firstWord -match '.+s$'
						if (-not $isThirdPersonSingular) {
							$methodSummaryVerbIssues++
							$methodSummaryVerbIssueDetails.Add(("{0}:{1}:Method '{2}' summary should start with a third-person singular simple-present verb. Current: {3}" -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), ($i + 1), $methodName, $summaryText))
						}
					}
				}
			}

			foreach ($pn in $paramNames) {
				if ($docBlock -notmatch ('<param\s+name="' + [regex]::Escape($pn) + '">')) {
					$missingParamTagIssues++
					$missingParamTagIssueDetails.Add(("{0}:{1}:Method '{2}' missing <param name=`"{3}`">." -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ""), ($i + 1), $methodName, $pn))
				}
			}

			$docParamMatches = [regex]::Matches($docBlock, '<param\s+name="(?<pn>[^"]+)">')
			foreach ($docParam in $docParamMatches) {
				$docParamName = $docParam.Groups['pn'].Value
				if ($docParamName -notin $paramNames) {
					$orphanedParamTagIssues++
					$orphanedParamTagIssueDetails.Add(("{0}:{1}:Method '{2}' has orphaned <param name=`"{3}`">." -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ""), ($i + 1), $methodName, $docParamName))
				}
			}

			if (($returnType -ne 'void') -and ($returnType -notmatch '^Task\s*$') -and ($returnType -notmatch '^Task<')) {
				if ($docBlock -notmatch '<returns>') {
					$missingReturnsTagIssues++
					$missingReturnsTagIssueDetails.Add(("{0}:{1}:Method '{2}' missing <returns> documentation." -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ""), ($i + 1), $methodName))
				}
			}

			if ($signatureEndLine -gt $i) {
				$i = $signatureEndLine
			}
		}

		$lineForTimeStepCheck = $lines[$i] -replace '<param\s+name="[^"]*"', '<param name="">'
		if ($lineForTimeStepCheck -match '^\s*///' -and $lineForTimeStepCheck -imatch '\b(time-step|timestep)\b') {
			$timeStepWordingIssues++
			$timeStepWordingIssueDetails.Add(("{0}:{1}:{2}" -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ""), ($i + 1), $lines[$i].Trim()))
		}


	}

	for ($i = 0; $i -lt $lines.Length; $i++) {
		if ($lines[$i] -notmatch '^\s*(?:(?:public|protected|internal|private)\s+)?(?<mods>(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|new\s+|required\s+|unsafe\s+|partial\s+)*)?(?<rtype>[A-Za-z_][\w\.<>,\[\]\?]*)\s+(?<name>[A-Za-z_]\w*)\s*(?<tail>\{|=>|\{.*\})?\s*$') {
			continue
		}

		$propertyName = $matches['name']
		$returnType = $matches['rtype']
		$normalizedReturnType = ($returnType -replace '\?', '').Trim()
		$isBoolProperty = $normalizedReturnType -eq 'bool'
		$isEnumProperty = $enumTypeNames.Contains($normalizedReturnType)
		if ($returnType -in @('class', 'struct', 'interface', 'enum', 'record', 'delegate')) {
			continue
		}

		$propertyTextBuilder = New-Object System.Text.StringBuilder
		$propertyEndLine = $i
		$braceDepth = 0
		$startedBraceBlock = $false
		$foundPropertyTerminator = $false

		for ($j = $i; $j -lt [Math]::Min($lines.Length, $i + 50); $j++) {
			$line = $lines[$j]
			$null = $propertyTextBuilder.AppendLine($line)

			$openCount = ([regex]::Matches($line, '\{')).Count
			$closeCount = ([regex]::Matches($line, '\}')).Count
			if ($openCount -gt 0) {
				$startedBraceBlock = $true
			}
			$braceDepth += $openCount
			$braceDepth -= $closeCount

			if ($line -match '=>\s*.+;\s*$') {
				$propertyEndLine = $j
				$foundPropertyTerminator = $true
				break
			}

			if ($startedBraceBlock -and $braceDepth -le 0) {
				$propertyEndLine = $j
				$foundPropertyTerminator = $true
				break
			}
		}

		if (-not $foundPropertyTerminator) {
			continue
		}

		$propertyText = $propertyTextBuilder.ToString()
		if ($propertyText -match '\(') {
			continue
		}

		if ($propertyText -notmatch '\bget\b') {
			continue
		}

		$hasSetter = $propertyText -match '\bset\b' -or $propertyText -match '\binit\b'
		if ($propertyText -match '\bprivate\s+set\b' -or
			$propertyText -match '\bprivate\s+init\b' -or
			$propertyText -match '\bprotected\s+set\b' -or
			$propertyText -match '\bprotected\s+init\b' -or
			$propertyText -match '\binternal\s+set\b' -or
			$propertyText -match '\binternal\s+init\b') {
			$hasSetter = $false
		}
		$requiredPrefix = if ($hasSetter) { 'Gets or sets' } else { 'Gets' }

		$docLines = [System.Collections.Generic.List[string]]::new()
		$summaryStart = -1
		$hasInheritdoc = $false
		for ($j = $i - 1; $j -ge [Math]::Max(0, $i - 40); $j--) {
			$trimmed = $lines[$j].Trim()

			if ($trimmed -eq '') {
				if ($docLines.Count -gt 0) {
					break
				}
				continue
			}

			if ($trimmed -match '^\[.*\]$') {
				continue
			}

			if ($trimmed -match '^///') {
				if ($trimmed -match '<inheritdoc\s*/>' -or $trimmed -match '<inheritdoc\b[^>]*>') {
					$hasInheritdoc = $true
				}
				$docLines.Insert(0, $lines[$j])
				if ($trimmed -match '^///\s*<summary>') {
					$summaryStart = $j
				}
				continue
			}

			break
		}

		if ($hasInheritdoc) {
			continue
		}

		if ($summaryStart -lt 0) {
			$missingPropertySummaryIssues++
			$missingPropertySummaryIssueDetails.Add(("{0}:{1}:Property '{2}' is missing a <summary> tag." -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), ($i + 1), $propertyName))
		}

		$summaryText = ''
		if ($summaryStart -ge 0) {
			if ($lines[$summaryStart] -match '^\s*///\s*<summary>(?<txt>.*?)</summary>\s*$') {
				$summaryText = $matches['txt'].Trim()
			}
			else {
				$summaryEnd = -1
				for ($k = $summaryStart + 1; $k -lt [Math]::Min($lines.Length, $summaryStart + 25); $k++) {
					if ($lines[$k] -match '^\s*///\s*</summary>') {
						$summaryEnd = $k
						break
					}
				}

				if ($summaryEnd -gt $summaryStart) {
					$content = @()
					for ($k = $summaryStart + 1; $k -lt $summaryEnd; $k++) {
						if ($lines[$k] -match '^\s*///\s+(?!<)(?<txt>.+)$') {
							$content += $matches['txt'].Trim()
						}
					}
					$summaryText = ($content -join ' ').Trim()
				}
			}
		}

		if ([string]::IsNullOrWhiteSpace($summaryText) -or $summaryText -notmatch ('^' + [regex]::Escape($requiredPrefix) + '\b')) {
			$propertySummaryPrefixIssues++
			$lineNumber = if ($summaryStart -ge 0) { $summaryStart + 1 } else { $i + 1 }
			$currentText = if ([string]::IsNullOrWhiteSpace($summaryText)) { '<missing summary text>' } else { $summaryText }
			$propertySummaryPrefixIssueDetails.Add(("{0}:{1}:Property '{2}' summary should start with '{3}'. Current: {4}" -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), $lineNumber, $propertyName, $requiredPrefix, $currentText))
		}

		if ($isBoolProperty -and -not [string]::IsNullOrWhiteSpace($summaryText)) {
			$hasSetterForBool = $hasSetter
			$requiredVerb = if ($hasSetterForBool) { 'specifying' } else { 'indicating' }
			$requiredValuePrefix = "$requiredPrefix a value $requiredVerb"
			if ($summaryText -notmatch ('^' + [regex]::Escape($requiredValuePrefix) + '\b')) {
				$propertyValueSpecifyingIssues++
				$lineNumber = if ($summaryStart -ge 0) { $summaryStart + 1 } else { $i + 1 }
				$propertyKind = 'bool'
				$propertyValueSpecifyingIssueDetails.Add(("{0}:{1}:Property '{2}' ({3}) summary should start with '{4}'. Current: {5}" -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), $lineNumber, $propertyName, $propertyKind, $requiredValuePrefix, $summaryText))
			}
		}

		if (-not $isBoolProperty -and -not $isEnumProperty -and -not [string]::IsNullOrWhiteSpace($summaryText)) {
			$requiredArticlePrefix = "$requiredPrefix "
			if ($summaryText -match ('^' + [regex]::Escape($requiredArticlePrefix))) {
				$remainder = $summaryText.Substring($requiredArticlePrefix.Length).TrimStart()
				if ($remainder -notmatch '^(a|an|the)\b') {
					$propertyArticleAfterGetsIssues++
					$lineNumber = if ($summaryStart -ge 0) { $summaryStart + 1 } else { $i + 1 }
					$propertyArticleAfterGetsIssueDetails.Add(("{0}:{1}:Property '{2}' summary should use 'a', 'an', or 'the' after '{3}'. Current: {4}" -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), $lineNumber, $propertyName, $requiredPrefix, $summaryText))
				}
			}
		}

		if ($propertyEndLine -gt $i) {
			$i = $propertyEndLine
		}
	}

	for ($i = 0; $i -lt $lines.Length; $i++) {
		if ($lines[$i] -notmatch '^\s*private\s+(?<rest>.+)$') {
			continue
		}

		if ($lines[$i] -match '^\s*private\s+(class|interface|struct|enum|record)\b') {
			continue
		}

		if ($lines[$i] -match '^\s*private\s+(set|get|init)\b') {
			continue
		}

		$hasSummaryDoc = Has-SummaryDocAbove -lines $lines -lineIndex $i
		if (-not $hasSummaryDoc) {
			$declName = '<unknown>'
			if ($lines[$i] -match '(?<n>[A-Za-z_]\w*)\s*(\(|\{|=>|=|;)') {
				$declName = $matches['n']
			}
			$missingPrivateFieldSummaryIssues++
			$missingPrivateFieldSummaryIssueDetails.Add(("{0}:{1}:Private declaration '{2}' is missing a <summary> tag." -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), ($i + 1), $declName))
		}

		$declarationEnd = Get-DeclarationEndLine -lines $lines -startIndex $i
		if ($declarationEnd -gt $i) {
			$i = $declarationEnd
		}
	}

	for ($i = 0; $i -lt $lines.Length; $i++) {
		if (-not (Is-MemberDeclarationLine -line $lines[$i])) {
			continue
		}

		$declarationEnd = Get-DeclarationEndLine -lines $lines -startIndex $i
		if ($declarationEnd -ge ($lines.Length - 1)) {
			continue
		}

		$nextTrimmed = $lines[$declarationEnd + 1].Trim()
		if ($nextTrimmed -eq '' -or $nextTrimmed -eq '}') {
			if ($declarationEnd -gt $i) {
				$i = $declarationEnd
			}
			continue
		}

		$missingPrivateDeclarationSpacingIssues++
		$missingPrivateDeclarationSpacingIssueDetails.Add(("{0}:{1}:Declaration should be followed by a blank line. Current next line: {2}" -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), ($declarationEnd + 1), $lines[$declarationEnd + 1].Trim()))

		if ($declarationEnd -gt $i) {
			$i = $declarationEnd
		}
	}

	for ($i = 0; $i -lt $lines.Length; $i++) {
		if ($lines[$i] -notmatch '^\s*(public|protected|internal|private)?\s*(?:abstract\s+|sealed\s+|static\s+|partial\s+)*\b(class|interface|struct|enum|record)\s+(?<name>[A-Za-z_]\w*)\b') {
			continue
		}

		$typeKind = $matches[2]
		$typeName = $matches['name']
		$lineTrimmed = $lines[$i].Trim()
		if ($typeKind -eq 'class' -and $lineTrimmed -match '\s:\s*') {
			continue
		}
		$docLines = [System.Collections.Generic.List[string]]::new()
		$inAttributeBlock = $false
		for ($j = $i - 1; $j -ge 0; $j--) {
			$trimmed = $lines[$j].Trim()

			if ($trimmed -eq '') {
				if ($docLines.Count -gt 0) {
					break
				}
				continue
			}

			if ($trimmed -match '^\[') {
				$inAttributeBlock = $true
				continue
			}

			if ($trimmed -match '\]\s*$' -and $trimmed -notmatch '^///') {
				$inAttributeBlock = $true
				continue
			}

			if ($inAttributeBlock -and $trimmed -notmatch '^///') {
				continue
			}

			if ($inAttributeBlock -and $trimmed -match '^///') {
				$inAttributeBlock = $false
			}

			if ($trimmed -match '^///') {
				$docLines.Insert(0, $lines[$j])
				continue
			}

			break
		}

		$docBlock = ($docLines -join "`n")
		$hasInheritdoc = $docBlock -match '<inheritdoc\s*/>' -or $docBlock -match '<inheritdoc\b[^>]*>'
		$hasSummary = $docBlock -match '<summary>'
		if (-not $hasInheritdoc -and -not $hasSummary) {
			$missingTypeSummaryIssues++
			$missingTypeSummaryIssueDetails.Add(("{0}:{1}:Type '{2}' is missing a <summary> tag." -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), ($i + 1), $typeName))
		}

		if ($typeKind -eq 'interface' -and -not $hasInheritdoc -and $hasSummary) {
			$summaryText = ''
			$summaryLineNumber = $i + 1

			if ($docBlock -match '<summary>\s*(?<s>.*?)\s*</summary>') {
				$summaryText = $matches['s'].Trim()
			}
			elseif ($docBlock -match '<summary>(?<body>[\s\S]*?)</summary>') {
				$rawBody = $matches['body']
				$summaryParts = [System.Collections.Generic.List[string]]::new()
				foreach ($rawLine in ($rawBody -split "`n")) {
					if ($rawLine -match '^\s*///\s+(?!<)(?<txt>.+)$') {
						$summaryParts.Add($matches['txt'].Trim())
					}
				}
				$summaryText = ($summaryParts -join ' ').Trim()
			}

			for ($d = $i - 1; $d -ge 0; $d--) {
				$trimmed = $lines[$d].Trim()
				if ($trimmed -match '^///\s*<summary>') {
					$summaryLineNumber = $d + 1
					break
				}
				if ($trimmed -eq '' -and $docLines.Count -gt 0) {
					break
				}
			}

			$requiredPrefix = 'Defines a contract for'
			$prefixOk = $summaryText -match ('^' + [regex]::Escape($requiredPrefix) + '\b')
			$sentenceOk = $summaryText -match '[\.\!\?]$'
			$genericTemplatePattern = ('^Defines a contract for the <c>' + [regex]::Escape($typeName) + '</c> interface\.$')
			$genericTemplateUsed = $summaryText -match $genericTemplatePattern
			if (-not $prefixOk -or -not $sentenceOk -or $genericTemplateUsed) {
				$interfaceSummaryContractIssues++
				$currentText = if ([string]::IsNullOrWhiteSpace($summaryText)) { '<missing summary text>' } else { $summaryText }
				$extraRequirement = if ($genericTemplateUsed) { " and describe the represented capability (not just the interface name template)" } else { '' }
				$interfaceSummaryContractIssueDetails.Add(("{0}:{1}:Interface '{2}' summary must start with '{3}', be a complete sentence{4}. Current: {5}" -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), $summaryLineNumber, $typeName, $requiredPrefix, $extraRequirement, $currentText))
			}
		}

		if ($typeKind -eq 'class' -and -not $hasInheritdoc -and $hasSummary) {
			$summaryText = ''
			$summaryLineNumber = $i + 1

			if ($docBlock -match '<summary>\s*(?<s>.*?)\s*</summary>') {
				$summaryText = $matches['s'].Trim()
			}
			elseif ($docBlock -match '<summary>(?<body>[\s\S]*?)</summary>') {
				$rawBody = $matches['body']
				$summaryParts = [System.Collections.Generic.List[string]]::new()
				foreach ($rawLine in ($rawBody -split "`n")) {
					if ($rawLine -match '^\s*///\s+(?!<)(?<txt>.+)$') {
						$summaryParts.Add($matches['txt'].Trim())
					}
				}
				$summaryText = ($summaryParts -join ' ').Trim()
			}

			for ($d = $i - 1; $d -ge 0; $d--) {
				$trimmed = $lines[$d].Trim()
				if ($trimmed -match '^///\s*<summary>') {
					$summaryLineNumber = $d + 1
					break
				}
				if ($trimmed -eq '' -and $docLines.Count -gt 0) {
					break
				}
			}

			$firstWordMatch = [regex]::Match($summaryText, '^\s*(?<w>[A-Za-z]+)\b')
			$firstWordOk = $firstWordMatch.Success -and ($firstWordMatch.Groups['w'].Value -in @('Represents', 'Provides', 'Determines'))
			if (-not $firstWordOk) {
				$classSummaryFirstWordIssues++
				$currentText = if ([string]::IsNullOrWhiteSpace($summaryText)) { '<missing summary text>' } else { $summaryText }
				$classSummaryFirstWordIssueDetails.Add(("{0}:{1}:Class '{2}' summary must start with 'Represents', 'Provides', or 'Determines'. Current: {3}" -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ''), $summaryLineNumber, $typeName, $currentText))
			}
		}
	}

	for ($i = 1; $i -lt $lines.Length; $i++) {
		if ($lines[$i] -notmatch '^\s*///\s*</(summary|remarks|param|returns|value|exception)>\s*$') {
			continue
		}

		for ($j = $i - 1; $j -ge 0; $j--) {
			if ($lines[$j] -match '^\s*///\s+(?<txt>.+?)\s*$') {
				$text = $matches['txt'].Trim()
				if ($text -match '^</?\w+[^>]*>$') {
					continue
				}

				$terminalText = $text
				while ($terminalText -match '\s*</[^>]+>\s*$') {
					$terminalText = $terminalText -replace '\s*</[^>]+>\s*$', ''
				}
				$terminalText = $terminalText.TrimEnd()

				if ($terminalText -ne '' -and $terminalText -notmatch '[\.!\?:]$') {
					$docTerminalPunctuationIssues++
					$docTerminalPunctuationIssueDetails.Add(("{0}:{1}:{2}" -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ""), ($j + 1), $lines[$j].Trim()))
				}
				break
			}

			if ($lines[$j] -notmatch '^\s*///') {
				break
			}
		}
	}
}
$report['Doc terminal text lines missing punctuation'] = $docTerminalPunctuationIssues
$report['Doc uses timestep/time-step wording'] = $timeStepWordingIssues
$report['Types missing summary tags'] = $missingTypeSummaryIssues
$report['Methods missing summary tags'] = $missingMethodSummaryIssues
$report['Properties missing summary tags'] = $missingPropertySummaryIssues
$report['Private declarations missing summary tags'] = $missingPrivateFieldSummaryIssues
$report['Declarations missing blank line below entry'] = $missingPrivateDeclarationSpacingIssues
$report['Method summaries not starting with third-person singular verb'] = $methodSummaryVerbIssues
$report['Methods missing param tags'] = $missingParamTagIssues
$report['Methods with orphaned param tags'] = $orphanedParamTagIssues
$report['Non-void methods missing returns tags'] = $missingReturnsTagIssues
$report['Constructor summary uses non-compliant wording'] = $report['Constructor summary uses non-compliant wording'] + $constructorSummaryIssues + $typeConstructorDocIssues
$report['Property summaries not starting with Gets/Gets or sets'] = $propertySummaryPrefixIssues
$report['Bool/enum property summaries missing "a value specifying" wording'] = $propertyValueSpecifyingIssues
$report['Non-bool/enum property summaries missing article after Gets/Gets or sets'] = $propertyArticleAfterGetsIssues
$report['Class summaries not starting with approved first word'] = $classSummaryFirstWordIssues

# EventSubscribe handlers not using required event-name summary pattern.
$eventHandlerIssues = 0
$eventHandlerIssueDetails = [System.Collections.Generic.List[object]]::new()
$boolReturnIssues = 0
$boolReturnIssueDetails = [System.Collections.Generic.List[string]]::new()
foreach ($file in $files) {
	$lines = [System.IO.File]::ReadAllLines($file.FullName)

	for ($i = 0; $i -lt $lines.Length; $i++) {
		if ($lines[$i] -notmatch '^\s*(public|protected|internal|private)\s+(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|new\s+|async\s+|extern\s+|unsafe\s+|partial\s+)*(?<rtype>bool\??)\s+(?<name>[A-Za-z_]\w*)\s*\(') {
			continue
		}

		$methodName = $matches['name']
		$docLines = [System.Collections.Generic.List[string]]::new()
		for ($j = $i - 1; $j -ge 0; $j--) {
			$trimmed = $lines[$j].Trim()

			if ($trimmed -eq '') {
				if ($docLines.Count -gt 0) {
					break
				}
				continue
			}

			if ($trimmed -match '^\[.*\]$') {
				continue
			}

			if ($trimmed -match '^///') {
				$docLines.Insert(0, $lines[$j])
				continue
			}

			break
		}

		$docBlock = ($docLines -join "`n")
		if ($docBlock -match '<inheritdoc\s*/>' -or $docBlock -match '<inheritdoc\b[^>]*>') {
			continue
		}

		$returnsStart = -1
		$returnsText = ''
		for ($j = $i - 1; $j -ge [Math]::Max(0, $i - 30); $j--) {
			if ($lines[$j] -match '^\s*///\s*<returns>(?<txt>.*?)</returns>\s*$') {
				$returnsStart = $j
				$returnsText = $matches['txt'].Trim()
				break
			}

			if ($lines[$j] -match '^\s*///\s*<returns>\s*$') {
				$returnsStart = $j
				$returnsEnd = -1
				for ($k = $j + 1; $k -lt [Math]::Min($lines.Length, $i); $k++) {
					if ($lines[$k] -match '^\s*///\s*</returns>\s*$') {
						$returnsEnd = $k
						break
					}
				}
				if ($returnsEnd -gt $returnsStart) {
					$parts = @()
					for ($k = $returnsStart + 1; $k -lt $returnsEnd; $k++) {
						if ($lines[$k] -match '^\s*///\s+(?!<)(?<txt>.+)$') {
							$parts += $matches['txt'].Trim()
						}
					}
					$returnsText = ($parts -join ' ').Trim()
				}
				break
			}

			if ($lines[$j].Trim() -ne '' -and $lines[$j] -notmatch '^\s*///' -and $lines[$j] -notmatch '^\s*\[') {
				break
			}
		}

		$compliant = ($returnsText -match '^\s*True\s+if\s+.+(?:,|;)\s*otherwise\s+(?:false(?:\s+(?:when|if|for)\s+.+|\s*\(.+\)|\s*\-\s*.+)?|[^\.].+)\.?\s*$')
		if (-not $compliant) {
			$boolReturnIssues++
			$boolReturnIssueDetails.Add(("{0}:{1}:Method '{2}' bool return text should be 'True if [CONDITION], otherwise false.' Alternate explicit-state wording after 'otherwise' is also allowed (for example 'otherwise using pricing structure'). Current: {3}" -f $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, ""), ($i + 1), $methodName, ($(if ([string]::IsNullOrWhiteSpace($returnsText)) { '<missing>' } else { $returnsText }))))
		}
	}

	for ($i = 0; $i -lt $lines.Length; $i++) {
		if ($lines[$i] -match '^\s*\[EventSubscribe\("(?<evt>[^"]+)"\)\]') {
			$evt = $matches['evt']
			$hasCompliantSummary = $false
			$summaryLineNumber = 0
			$summaryText = ""
			$inheritdocLineNumber = 0
			$hasInheritdoc = $false
			for ($j = $i - 1; $j -ge [Math]::Max($i - 12, 0); $j--) {
				if ($lines[$j] -match '^\s*///\s*<inheritdoc\s*/>\s*$') {
					$hasInheritdoc = $true
					$inheritdocLineNumber = $j + 1
					break
				}
			}

			if ($hasInheritdoc) {
				continue
			}
			$summaryStart = -1
			for ($j = $i - 1; $j -ge [Math]::Max($i - 20, 0); $j--) {
				if ($lines[$j] -match '^\s*///\s*<summary>') {
					$summaryStart = $j
					break
				}
			}

			if ($summaryStart -ge 0) {
				$summaryLineNumber = $summaryStart + 1
				if ($lines[$summaryStart] -match '^\s*///\s*<summary>(?<txt>.*?)</summary>\s*$') {
					$summaryText = $matches['txt'].Trim()
				}
				else {
					$summaryEnd = -1
					for ($k = $summaryStart + 1; $k -lt [Math]::Min($i, $summaryStart + 20); $k++) {
						if ($lines[$k] -match '^\s*///\s*</summary>') {
							$summaryEnd = $k
							break
						}
					}

					if ($summaryEnd -gt $summaryStart) {
						$content = @()
						for ($k = $summaryStart + 1; $k -lt $summaryEnd; $k++) {
							if ($lines[$k] -match '^\s*///\s+(?!<)(?<txt>.+)$') {
								$content += $matches['txt'].Trim()
							}
						}
						$summaryText = ($content -join ' ').Trim()
					}
				}
			}

			if ($summaryText -match ('^An event handler responding to <c>' + [regex]::Escape($evt) + '</c> for .+')) {
				$hasCompliantSummary = $true
			}
			if (-not $hasCompliantSummary) {
				$eventHandlerIssues++
				$reason = "Summary is missing or does not match required format for event '$evt'."
				if ($hasInheritdoc) {
					$reason = "No explicit event-handler summary found. <inheritdoc/> is used (line $inheritdocLineNumber), but EventSubscribe handlers require explicit documentation: 'An event handler responding to <c>$evt</c> for ...'."
				}
				elseif ([string]::IsNullOrWhiteSpace($summaryText)) {
					$reason = "No summary line found within 12 lines above the EventSubscribe attribute."
				}
				elseif ($summaryText -notmatch '^An event handler responding to <c>') {
					$reason = "Summary does not start with required 'An event handler responding to <c>...</c> for ...' phrase."
				}
				elseif ($summaryText -notmatch ('<c>' + [regex]::Escape($evt) + '</c>')) {
					$reason = "Summary references a different event name than EventSubscribe('$evt')."
				}
				elseif ($summaryText -notmatch ' for .+') {
					$reason = "Summary does not include a clear action after 'for ...'."
				}

				$eventHandlerIssueDetails.Add([PSCustomObject]@{
					File = $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, "")
					SummaryLine = $summaryLineNumber
					EventLine = $i + 1
					EventName = $evt
					Summary = $summaryText
					Reason = $reason
				})
			}
		}
	}

}
$report['EventSubscribe handlers with non-compliant summary'] = $eventHandlerIssues
$report['Bool methods with non-compliant returns text'] = $boolReturnIssues

$advisoryLines = [System.Collections.Generic.List[string]]::new()
function Add-AdvisoryLine([string]$line) {
	$advisoryLines.Add($line)
}

Add-AdvisoryLine ("Advisory scan target: {0}" -f $TargetFolder)
Add-AdvisoryLine ("Files scanned: {0}" -f $files.Count)
Add-AdvisoryLine ""
Add-AdvisoryLine "Potential <inheritdoc/> opportunities (advisory only):"

$inheritdocOpportunities = [System.Collections.Generic.List[string]]::new()
$advisoryFileIndex = 0
foreach ($file in $files) {
	$advisoryFileIndex++
	if (($advisoryFileIndex % 20) -eq 0 -or $advisoryFileIndex -eq $files.Count) {
		Write-Output ("Advisory progress: {0}/{1} files scanned" -f $advisoryFileIndex, $files.Count)
	}

	$lines = [System.IO.File]::ReadAllLines($file.FullName)
	for ($i = 0; $i -lt $lines.Length; $i++) {
		if ($lines[$i] -notmatch '^\s*(public|protected|internal)\s+(?<mods>(?:override\s+)?)?(?<rtype>[A-Za-z_][\w\.<>,\[\]\?\s]*)\s+(?<name>[A-Za-z_]\w*)\s*(?:\{|\(|=>|$)') {
			continue
		}

		$memberName = $matches['name']
		$memberLine = $i + 1
		$docLines = [System.Collections.Generic.List[string]]::new()
		for ($j = $i - 1; $j -ge 0; $j--) {
			$trimmed = $lines[$j].Trim()
			if ($trimmed -eq '') {
				if ($docLines.Count -gt 0) { break }
				continue
			}
			if ($trimmed -match '^\[.*\]$') { continue }
			if ($trimmed -match '^///') {
				$docLines.Insert(0, $lines[$j])
				continue
			}
			break
		}

		if ($docLines.Count -eq 0) {
			continue
		}

		$docBlock = ($docLines -join "`n")
		if ($docBlock -match '<inheritdoc\s*/>' -or $docBlock -match '<inheritdoc\b[^>]*>') {
			continue
		}

		if ($lines[$i] -notmatch '\boverride\b') {
			continue
		}

		$summaryText = Get-SummaryTextFromDocBlock -docBlock $docBlock
		if ([string]::IsNullOrWhiteSpace($summaryText)) {
			continue
		}

		$relativePath = $file.FullName.Replace((Resolve-Path $RepoRoot).Path + [System.IO.Path]::DirectorySeparatorChar, '')
		$inheritdocOpportunities.Add(("{0}:{1}:Member '{2}' is override with explicit summary. Consider <inheritdoc/> if inherited docs are equivalent. Current summary: {3}" -f $relativePath, $memberLine, $memberName, $summaryText))
	}
}

if ($inheritdocOpportunities.Count -eq 0) {
	Add-AdvisoryLine "None"
}
else {
	$opportunities = @($inheritdocOpportunities)
	$originalCount = $opportunities.Count
	if ($MaxIssues -gt 0) {
		$opportunities = $opportunities | Select-Object -First $MaxIssues
	}
	if ($MaxIssues -gt 0 -and $originalCount -gt $MaxIssues) {
		Add-AdvisoryLine ("Truncated to first {0} of {1} entries due to MaxIssues." -f $MaxIssues, $originalCount)
	}
	$opportunities | ForEach-Object { Add-AdvisoryLine $_ }
}

$report.GetEnumerator() | ForEach-Object { Add-OutputLine ("{0}: {1}" -f $_.Key, $_.Value) }

if ($WriteLineDetails) {
	Write-GroupedIssueDetails -EmitToConsole
}

if (-not $WriteLineDetails -and -not [string]::IsNullOrWhiteSpace($LogFile)) {
	Write-GroupedIssueDetails
}

if ($ListDetails) {
	Add-OutputLine ""
	Add-OutputLine "EventSubscribe non-compliant summary details:"
	$details = $eventHandlerIssueDetails | Sort-Object File, EventLine
	$originalCount = @($details).Count
	if ($MaxIssues -gt 0) {
		$details = $details | Select-Object -First $MaxIssues
	}
	if ($MaxIssues -gt 0 -and $originalCount -gt $MaxIssues) {
		Add-OutputLine ("Truncated to first {0} of {1} entries due to MaxIssues." -f $MaxIssues, $originalCount)
	}
	($details | Select-Object File, SummaryLine, EventLine, EventName, Summary, Reason | Format-List | Out-String).TrimEnd().Split([Environment]::NewLine) | ForEach-Object { if ($_ -ne '') { Add-OutputLine $_ } }
}

if (-not [string]::IsNullOrWhiteSpace($LogFile)) {
	$resolvedLogFile = if ([System.IO.Path]::IsPathRooted($LogFile)) { $LogFile } else { Join-Path $RepoRoot $LogFile }
	$logDir = Split-Path $resolvedLogFile -Parent
	if (-not (Test-Path $logDir)) {
		New-Item -Path $logDir -ItemType Directory -Force | Out-Null
	}
	[System.IO.File]::WriteAllLines($resolvedLogFile, $outputLines, [System.Text.UTF8Encoding]::new($false))
}

if (-not [string]::IsNullOrWhiteSpace($AdvisoryLogFile)) {
	$resolvedAdvisoryLogFile = if ([System.IO.Path]::IsPathRooted($AdvisoryLogFile)) { $AdvisoryLogFile } else { Join-Path $RepoRoot $AdvisoryLogFile }
	$advisoryLogDir = Split-Path $resolvedAdvisoryLogFile -Parent
	if (-not (Test-Path $advisoryLogDir)) {
		New-Item -Path $advisoryLogDir -ItemType Directory -Force | Out-Null
	}
	[System.IO.File]::WriteAllLines($resolvedAdvisoryLogFile, $advisoryLines, [System.Text.UTF8Encoding]::new($false))
}
