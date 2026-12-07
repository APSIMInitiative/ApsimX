param(
	[Parameter(Mandatory = $false)]
	[string]$TargetFolder = "Models/CLEM/Activities",

	[Parameter(Mandatory = $false)]
	[string[]]$ExcludeFolders = @(),

	[Parameter(Mandatory = $false)]
	[string]$RepoRoot = (Resolve-Path ".").Path
)

$fullTarget = Join-Path $RepoRoot $TargetFolder
if (-not (Test-Path $fullTarget)) {
	throw "Target folder not found: $fullTarget"
}

function Remove-TypeLevelConstructorRemarksAndReturns {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*(public|protected|internal|private)?\s*(?:abstract\s+|sealed\s+|static\s+|partial\s+)*\b(class|interface|struct|enum|record)\s+(?<name>[A-Za-z_]\w*)\b') {
			continue
		}

		$typeStart = $i
		$docStart = -1
		for ($j = $typeStart - 1; $j -ge 0; $j--) {
			$trim = $lines[$j].Trim()
			if ($trim -eq '') {
				if ($docStart -ge 0) { break }
				continue
			}
			if ($trim -match '^\[.*\]$') { continue }
			if ($trim -match '^///') {
				$docStart = $j
				continue
			}
			break
		}

		if ($docStart -lt 0) {
			continue
		}

		$docEnd = $typeStart - 1
		for ($k = $docEnd; $k -ge $docStart; $k--) {
			$line = $lines[$k]

			if ($line -match '^\s*///\s*<returns>.*</returns>\s*$') {
				$lines.RemoveAt($k)
				continue
			}

			if ($line -match '^\s*///\s*<returns>\s*$') {
				$returnsStart = $k
				$returnsEnd = -1
				for ($m = $k + 1; $m -le $docEnd; $m++) {
					if ($lines[$m] -match '^\s*///\s*</returns>\s*$') {
						$returnsEnd = $m
						break
					}
				}
				if ($returnsEnd -ge $returnsStart) {
					for ($m = $returnsEnd; $m -ge $returnsStart; $m--) {
						$lines.RemoveAt($m)
					}
					$k = $returnsStart - 1
				}
				continue
			}

			if ($line -match '^\s*///\s*<remarks>\s*Constructor\.?\s*</remarks>\s*$') {
				$lines.RemoveAt($k)
				continue
			}

			if ($line -match '^\s*///\s*<remarks>\s*$') {
				$remarksStart = $k
				$remarksEnd = -1
				$remarksText = [System.Collections.Generic.List[string]]::new()
				for ($m = $k + 1; $m -le $docEnd; $m++) {
					if ($lines[$m] -match '^\s*///\s*</remarks>\s*$') {
						$remarksEnd = $m
						break
					}
					if ($lines[$m] -match '^\s*///\s+(?!<)(?<txt>.+?)\s*$') {
						$remarksText.Add($matches['txt'].Trim())
					}
				}

				if ($remarksEnd -ge $remarksStart) {
					$joinedRemarks = ($remarksText -join ' ').Trim()
					if ($joinedRemarks -match '^(?i)Constructor\.?$') {
						for ($m = $remarksEnd; $m -ge $remarksStart; $m--) {
							$lines.RemoveAt($m)
						}
						$k = $remarksStart - 1
					}
				}
			}
		}
	}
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

function Ensure-MethodParamAndReturnsDocs {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		$methodSignature = $lines[$i]
		$signatureEndLine = $i

		if ($methodSignature -match '^\s*(public|protected|internal|private)\s+' -and $methodSignature.Contains('(') -and $methodSignature -notmatch '\)\s*(?:\{.*\}|\{|=>|;)\s*$') {
			for ($join = $i + 1; $join -lt [Math]::Min($lines.Count, $i + 12); $join++) {
				$methodSignature = "$methodSignature $($lines[$join].Trim())"
				if ($lines[$join] -match '^\s*\{\s*$' -and $methodSignature -match '\)\s*\{\s*$') {
					$signatureEndLine = $join
					break
				}
				if ($lines[$join] -match '\)\s*(?:\{.*\}|\{|=>|;)\s*$') {
					$signatureEndLine = $join
					break
				}
			}
		}

		if ($methodSignature -notmatch '^\s*(public|protected|internal|private)\s+(?<mods>(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|new\s+|async\s+|extern\s+|unsafe\s+|partial\s+)*)?(?<rtype>[A-Za-z_][\w\.<>,\[\]\?\s]*)\s+(?<name>[A-Za-z_]\w*)\s*\((?<params>.*)\)\s*(?:\{.*\}|\{|=>|;)\s*$') {
			continue
		}

		$methodName = $matches['name']
		$returnType = $matches['rtype'].Trim()
		$paramsSig = $matches['params']

		if ($methodName -eq $returnType) { continue }
		if ($returnType -in @('class', 'struct', 'interface', 'enum', 'record', 'delegate')) { continue }
		if ($methodName -in @('if', 'for', 'foreach', 'while', 'switch', 'catch', 'lock', 'using', 'return')) { continue }

		$probe = $i - 1
		while ($probe -ge 0 -and $lines[$probe].Trim() -eq '') { $probe-- }
		while ($probe -ge 0 -and $lines[$probe] -match '^\s*\[.*\]\s*$') { $probe-- }
		if ($probe -lt 0 -or $lines[$probe] -notmatch '^\s*///') { continue }

		$docEnd = $probe
		$docStart = $docEnd
		while ($docStart -gt 0 -and $lines[$docStart - 1] -match '^\s*///') { $docStart-- }

		$docBlock = ($lines[$docStart..$docEnd] -join "`n")
		$indent = ([regex]::Match($lines[$i], '^\s*')).Value
		$hasInheritdoc = $docBlock -match '<inheritdoc\s*/>' -or $docBlock -match '<inheritdoc\b[^>]*>'
		if ($hasInheritdoc) {
			for ($j = $docEnd; $j -ge $docStart; $j--) {
				if ($lines[$j] -match '^\s*///\s*<(param|returns)\b') {
					$lines.RemoveAt($j)
					if ($j -le $docEnd) { $docEnd-- }
					if ($j -lt $i) { $i-- }
				}
			}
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
					if ($pn -ne 'this') { $null = $paramNames.Add($pn) }
				}
			}
		}

		$insertions = [System.Collections.Generic.List[string]]::new()
		for ($j = $docEnd; $j -ge $docStart; $j--) {
			if ($lines[$j] -match '^\s*///\s*<param\s+name="(?<pn>[^"]+)">') {
				$docParamName = $matches['pn']
				if ($docParamName -notin $paramNames) {
					$lines.RemoveAt($j)
					if ($j -le $docEnd) { $docEnd-- }
					if ($j -lt $i) { $i-- }
				}
			}
		}

		$docBlock = ($lines[$docStart..$docEnd] -join "`n")
		foreach ($pn in $paramNames) {
			if ($docBlock -notmatch ('<param\s+name="' + [regex]::Escape($pn) + '">')) {
				$insertions.Add("$indent/// <param name=`"$pn`">The $pn.</param>")
			}
		}

		if (($returnType -ne 'void') -and ($returnType -notmatch '^Task\s*$') -and ($returnType -notmatch '^Task<') -and ($docBlock -notmatch '<returns>')) {
			if (($returnType -replace '\?', '') -eq 'bool') {
				$insertions.Add("$indent/// <returns>True if the condition is met, otherwise false.</returns>")
			}
			else {
				$insertions.Add("$indent/// <returns>The resulting value.</returns>")
			}
		}

		if ($insertions.Count -gt 0) {
			$insertIndex = $docEnd + 1
			$returnsIndex = -1
			for ($j = $docStart; $j -le $docEnd; $j++) {
				if ($lines[$j] -match '^\s*///\s*<returns>') {
					$returnsIndex = $j
					break
				}
			}
			if ($returnsIndex -ge 0) { $insertIndex = $returnsIndex }
			for ($j = 0; $j -lt $insertions.Count; $j++) {
				$lines.Insert($insertIndex + $j, $insertions[$j])
			}
			$i += $insertions.Count
		}

		if ($signatureEndLine -gt $i) {
			$i = $signatureEndLine
		}
	}
}

function Normalize-BoolPropertySummaries {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^(?<indent>\s*)///\s*<summary>(?<text>[^<]+)</summary>\s*$') { continue }
		$summaryText = $matches['text'].Trim()
		if ($summaryText -notmatch '^Does\s+') { continue }

		$declLine = -1
		for ($j = $i + 1; $j -lt [Math]::Min($lines.Count, $i + 25); $j++) {
			$trim = $lines[$j].Trim()
			if ($trim -eq '' -or $trim -match '^\[' -or $trim -match '^///') { continue }
			$declLine = $j
			break
		}
		if ($declLine -lt 0) { continue }
		if ($lines[$declLine] -notmatch '^\s*(?:(?:public|protected|internal|private)\s+)?(?<mods>(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|new\s+|required\s+|unsafe\s+|partial\s+)*)?bool\??\s+[A-Za-z_]\w*\s*\{') { continue }

		$propertyHeader = $lines[$declLine]
		for ($k = $declLine + 1; $k -lt [Math]::Min($lines.Count, $declLine + 12); $k++) {
			$propertyHeader += " $($lines[$k].Trim())"
			if ($lines[$k] -match '\}') { break }
		}

		$hasSetter = $propertyHeader -match '(?<!private\s)(?<!protected\s)(?<!internal\s)\bset\s*;' -or $propertyHeader -match '(?<!private\s)(?<!protected\s)(?<!internal\s)\binit\s*;'
		if ($propertyHeader -match '\bprivate\s+set\s*;' -or $propertyHeader -match '\bprivate\s+init\s*;') { $hasSetter = $false }

		$tail = $summaryText -replace '^Does\s+', ''
		$tail = $tail -replace '\.$', ''
		if ([string]::IsNullOrWhiteSpace($tail)) { $tail = 'the condition is met' }
		$tail = $tail.Substring(0, 1).ToLowerInvariant() + $tail.Substring(1)

		$replacement = if ($hasSetter) { "Gets or sets a value specifying whether $tail." } else { "Gets a value specifying whether $tail." }
		$indent = $matches['indent']
		$lines[$i] = "$indent/// <summary>$replacement</summary>"
	}
}

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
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
$script:EnumTypeNames = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
$enumSourceRoot = Join-Path $RepoRoot 'Models/CLEM'
$enumFiles = if (Test-Path $enumSourceRoot) { Get-ChildItem -Path $enumSourceRoot -Filter '*.cs' -File -Recurse } else { $files }
foreach ($enumFile in $enumFiles) {
	$enumLines = [System.IO.File]::ReadAllLines($enumFile.FullName)
	foreach ($enumLine in $enumLines) {
		if ($enumLine -match '^\s*(public|protected|internal|private)?\s*enum\s+(?<name>[A-Za-z_]\w*)\b') {
			$null = $script:EnumTypeNames.Add($matches['name'])
		}
	}
}

function Ensure-PeriodBeforeClosingXmlDocTags {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 1; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*///\s*</(summary|remarks|param|returns|value|exception)>\s*$') {
			continue
		}

		for ($j = $i - 1; $j -ge 0; $j--) {
			if ($lines[$j] -match '^\s*///\s+(?<txt>.+?)\s*$') {
				$text = $matches['txt']
				if ($text -match '^</?\w+[^>]*>$') {
					continue
				}

				$terminalText = $text
				while ($terminalText -match '\s*</[^>]+>\s*$') {
					$terminalText = $terminalText -replace '\s*</[^>]+>\s*$', ''
				}
				$terminalText = $terminalText.TrimEnd()

				if ($terminalText -eq '') {
					break
				}

				if ($terminalText -notmatch '[\.!\?:]$') {
					if ($text -match '^(?<lead>.*?)(?<close>(\s*</[^>]+>\s*)+)$') {
						$lead = $matches['lead'].TrimEnd()
						$close = $matches['close']
						$indent = ([regex]::Match($lines[$j], '^\s*')).Value
						$lines[$j] = "$indent/// $lead.$close"
					}
					else {
						$lines[$j] = $lines[$j] + '.'
					}
				}
				break
			}

			if ($lines[$j] -notmatch '^\s*///') {
				break
			}
		}
	}
}

function Normalize-WrappedContinuationCapitalization {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 1; $i -lt $lines.Count; $i++) {
		$prevMatch = [regex]::Match($lines[$i - 1], '^(?<indent>\s*)///\s+(?!<)(?<txt>.+?)\s*$')
		$currMatch = [regex]::Match($lines[$i], '^(?<indent>\s*)///\s+(?!<)(?<txt>.+?)\s*$')
		if (-not $prevMatch.Success -or -not $currMatch.Success) {
			continue
		}

		$prevText = $prevMatch.Groups['txt'].Value.TrimEnd()
		if ($prevText -match '[\.!\?:]$') {
			continue
		}

		$text = $currMatch.Groups['txt'].Value
		$alpha = [regex]::Match($text, '[A-Za-z]')
		if (-not $alpha.Success) {
			continue
		}

		if (-not [char]::IsUpper($alpha.Value[0])) {
			continue
		}

		$suffix = $text.Substring($alpha.Index)
		if ($suffix -match '^[A-Z]{2,}\b') {
			continue
		}

		$chars = $text.ToCharArray()
		$chars[$alpha.Index] = [char]::ToLowerInvariant($chars[$alpha.Index])
		$indent = $currMatch.Groups['indent'].Value
		$lines[$i] = "$indent/// $(-join $chars)"
	}
}

function Normalize-BoolReturnsWording {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -imatch '^(?<indent>\s*)///\s*<returns>\s*true\s+if\s+(?<cond>.+?)(?:\s*;\s*|\s*,\s*)otherwise\s+false\.?\s*</returns>\s*$') {
			$indent = $matches['indent']
			$cond = $matches['cond'].Trim()
			$lines[$i] = "$indent/// <returns>True if $cond, otherwise false.</returns>"
		}
	}
}

function Normalize-TimeStepWording {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -match '^\s*///') {
			$lines[$i] = $lines[$i] -creplace '(<param\s+name=")time\s+step("\s*>)', '${1}timestep${2}'

			if ($lines[$i] -match '^(?<open>\s*///\s*<param\s+name="[^"]+">)(?<text>.*?)(?<close></param>\s*)$') {
				$text = $matches['text'] -creplace '(?<![A-Za-z])timestep(?![A-Za-z])', 'time step'
				$text = $text -creplace '(?<![A-Za-z])time-step(?![A-Za-z])', 'time step'
				$lines[$i] = "$($matches['open'])$text$($matches['close'])"
			}
			else {
				$lines[$i] = $lines[$i] -creplace '(?<![A-Za-z])timestep(?![A-Za-z])', 'time step'
				$lines[$i] = $lines[$i] -creplace '(?<![A-Za-z])time-step(?![A-Za-z])', 'time step'
			}
		}
	}
}

function Get-PropertySummaryText {
	param(
		[System.Collections.Generic.List[string]]$lines,
		[int]$summaryStart,
		[int]$summaryEnd
	)

	if ($summaryStart -eq $summaryEnd -and $lines[$summaryStart] -match '^\s*///\s*<summary>(?<txt>.*?)</summary>\s*$') {
		return $matches['txt'].Trim()
	}

	$content = @()
	for ($k = $summaryStart + 1; $k -lt $summaryEnd; $k++) {
		if ($lines[$k] -match '^\s*///\s+(?!<)(?<txt>.+)$') {
			$content += $matches['txt'].Trim()
		}
	}

	return ($content -join ' ').Trim()
}

function Set-PropertySummaryText {
	param(
		[System.Collections.Generic.List[string]]$lines,
		[int]$summaryStart,
		[int]$summaryEnd,
		[string]$newText
	)

	if ($summaryStart -eq $summaryEnd -and $lines[$summaryStart] -match '^(?<indent>\s*)///\s*<summary>.*</summary>\s*$') {
		$indent = $matches['indent']
		$lines[$summaryStart] = "$indent/// <summary>$newText</summary>"
		return
	}

	for ($k = $summaryStart + 1; $k -lt $summaryEnd; $k++) {
		if ($lines[$k] -match '^(?<indent>\s*)///\s+(?!<).+$') {
			$indent = $matches['indent']
			$lines[$k] = "$indent/// $newText"
			for ($r = $summaryEnd - 1; $r -gt $k; $r--) {
				if ($lines[$r] -match '^\s*///\s+(?!<).+$') {
					$lines.RemoveAt($r)
					$summaryEnd--
				}
			}
			return
		}
	}
}

function Normalize-PropertySummariesGets {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*(?:(?:public|protected|internal|private)\s+)?(?<mods>(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|new\s+|required\s+|unsafe\s+|partial\s+)*)?(?<type>[A-Za-z_][\w\.<>,\[\]\?]*)\s+(?<name>[A-Za-z_]\w*)\s*(\{|=>|$)') {
			continue
		}

		$typeName = $matches['type']
		$propertyName = $matches['name']
		$normalizedTypeName = ($typeName -replace '\?', '').Trim()
		if ($normalizedTypeName -in @('class', 'struct', 'interface', 'enum', 'record', 'delegate')) {
			continue
		}
		if ($lines[$i] -match '^\s*(public|protected|internal|private)?\s*(?:abstract\s+|sealed\s+|static\s+|partial\s+)*\b(class|interface|struct|enum|record)\s+') {
			continue
		}
		$isEnum = $script:EnumTypeNames.Contains($normalizedTypeName)

		$propertyHeader = $lines[$i]
		$lineTerminatesProperty = $lines[$i] -match '\}\s*$' -or $lines[$i] -match '=>\s*.+;\s*$'
		$endSearch = [Math]::Min($lines.Count - 1, $i + 25)
		if (-not $lineTerminatesProperty) {
			for ($j = $i + 1; $j -le $endSearch; $j++) {
				$propertyHeader += " $($lines[$j].Trim())"
				if ($lines[$j] -match '\}' -or $lines[$j] -match '=>\s*.+;\s*$') {
					break
				}
			}
		}

		if ($propertyHeader -notmatch '\bget\s*(\{|;)') {
			continue
		}

		$hasPublicSetter = ($propertyHeader -match '\bset\s*(;|\{)' -or $propertyHeader -match '\binit\s*(;|\{)')
		if ($propertyHeader -match '\bprivate\s+set\s*(;|\{)' -or
			$propertyHeader -match '\bprivate\s+init\s*(;|\{)' -or
			$propertyHeader -match '\bprotected\s+set\s*(;|\{)' -or
			$propertyHeader -match '\bprotected\s+init\s*(;|\{)' -or
			$propertyHeader -match '\binternal\s+set\s*(;|\{)' -or
			$propertyHeader -match '\binternal\s+init\s*(;|\{)') {
			$hasPublicSetter = $false
		}
		$isBool = $normalizedTypeName -eq 'bool'
		$isBoolOrEnum = $isBool -or $isEnum

		$summaryStart = -1
		$summaryEnd = -1
		for ($j = $i - 1; $j -ge [Math]::Max(0, $i - 25); $j--) {
			if ($lines[$j] -match '^\s*///\s*<summary>\s*$') {
				$summaryStart = $j
				for ($k = $j + 1; $k -lt [Math]::Min($lines.Count, $i); $k++) {
					if ($lines[$k] -match '^\s*///\s*</summary>\s*$') {
						$summaryEnd = $k
						break
					}
				}
				break
			}

			if ($lines[$j] -match '^\s*///\s*<summary>.*</summary>\s*$') {
				$summaryStart = $j
				$summaryEnd = $j
				break
			}

			if ($lines[$j].Trim() -ne '' -and $lines[$j] -notmatch '^\s*///' -and $lines[$j] -notmatch '^\s*\[') {
				break
			}
		}

		if ($summaryStart -lt 0 -or $summaryEnd -lt 0) {
			continue
		}

		$summaryText = Get-PropertySummaryText -lines $lines -summaryStart $summaryStart -summaryEnd $summaryEnd
		if ([string]::IsNullOrWhiteSpace($summaryText)) {
			continue
		}

		$body = $summaryText.Trim()
		$body = $body -replace '\.$', ''
		$body = $body -replace '^Gets or sets a value indicating whether\s+', ''
		$body = $body -replace '^Gets a value indicating whether\s+', ''
		$body = $body -replace '^Gets or sets a value specifying whether\s+', ''
		$body = $body -replace '^Gets a value specifying whether\s+', ''
		$body = $body -replace '^Gets or sets\s+', ''
		$body = $body -replace '^Gets\s+', ''
		$body = $body -replace '^The\s+<c>[^<]+</c>\s+property\s+', ''
		$body = $body -replace '^The\s+' + [regex]::Escape($propertyName) + '\s+property\s+', ''
		$body = $body -replace '^This\s+property\s+', ''
		$body = $body -replace '^A\s+flag\s+to\s+indicate\s+if\s+', 'whether '
		$body = $body -replace '^a\s+flag\s+to\s+indicate\s+if\s+', 'whether '
		$body = $body -replace '^Does\s+', ''
		$body = $body -replace '^(specifies|Specifies|provides|Provides|indicates|Indicates)\s+', ''
		$body = $body -replace '^provid[a-zA-Z]*\s+', ''

		if ([string]::IsNullOrWhiteSpace($body)) {
			$body = 'value'
		}

		if ($isBool) {
			$body = $body -replace '^(whether\s+|Whether\s+)', ''
			$body = $body.Substring(0, 1).ToLowerInvariant() + $body.Substring(1)
			$isUserSelectable = $hasPublicSetter
			$boolVerb = if ($isUserSelectable) { 'specifying' } else { 'indicating' }
			if ($hasPublicSetter) {
				$newSummary = "Gets or sets a value $boolVerb whether $body."
			}
			else {
				$newSummary = "Gets a value $boolVerb whether $body."
			}
		}
		elseif ($isEnum) {
			$body = $body -replace '^(whether\s+|Whether\s+)', ''
			$body = $body.Substring(0, 1).ToLowerInvariant() + $body.Substring(1)
			$isUserSelectable = $hasPublicSetter
			$enumVerb = if ($isUserSelectable) { 'specifying' } else { 'indicating' }
			$body = $body -replace '^(a\s+value\s+specifying\s+|a\s+value\s+indicating\s+)', ''
			$body = $body.Trim()
			if ($body -notmatch '^(a|an|the)\b') {
				$body = "the $body"
			}
			if ($hasPublicSetter) {
				$newSummary = "Gets or sets a value $enumVerb $body."
			}
			else {
				$newSummary = "Gets a value $enumVerb $body."
			}
		}
		else {
			$body = $body.Substring(0, 1).ToLowerInvariant() + $body.Substring(1)
			if ($body -notmatch '^(a|an|the)\b') {
				$body = "the $body"
			}
			if ($hasPublicSetter) {
				$newSummary = "Gets or sets $body."
			}
			else {
				$newSummary = "Gets $body."
			}
		}

		Set-PropertySummaryText -lines $lines -summaryStart $summaryStart -summaryEnd $summaryEnd -newText $newSummary
	}

}

function Add-DocsForUndocumentedMethods {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		$methodSignature = $lines[$i]
		$signatureEndLine = $i

		if ($methodSignature -match '^\s*(public|protected|internal|private)\s+' -and $methodSignature.Contains('(') -and $methodSignature -notmatch '\)\s*(?:\{.*\}|\{|=>|;)\s*$') {
			for ($join = $i + 1; $join -lt [Math]::Min($lines.Count, $i + 12); $join++) {
				$methodSignature = "$methodSignature $($lines[$join].Trim())"
				if ($lines[$join] -match '^\s*\{\s*$' -and $methodSignature -match '\)\s*\{\s*$') {
					$signatureEndLine = $join
					break
				}
				if ($lines[$join] -match '\)\s*(?:\{.*\}|\{|=>|;)\s*$') {
					$signatureEndLine = $join
					break
				}
			}
		}

		if ($methodSignature -notmatch '^\s*(public|protected|internal|private)\s+(?<mods>(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|new\s+|async\s+|extern\s+|unsafe\s+|partial\s+)*)?(?<rtype>[A-Za-z_][\w\.<>,\[\]\?\s]*)\s+(?<name>[A-Za-z_]\w*)\s*\((?<params>.*)\)\s*(?:\{.*\}|\{|=>|;)\s*$') {
			continue
		}

		$methodName = $matches['name']
		$returnType = $matches['rtype'].Trim()
		$paramsSig = $matches['params']
		if ($methodName -eq $returnType) { continue }
		if ($returnType -in @('class', 'struct', 'interface', 'enum', 'record', 'delegate')) { continue }

		$probe = $i - 1
		while ($probe -ge 0 -and $lines[$probe].Trim() -eq '') { $probe-- }
		while ($probe -ge 0 -and $lines[$probe] -match '^\s*\[.*\]\s*$') { $probe-- }

		if ($probe -ge 0 -and $lines[$probe] -match '^\s*///') {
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

		$insertIndex = $i
		$scan = $i - 1
		while ($scan -ge 0 -and $lines[$scan].Trim() -eq '') { $scan-- }
		while ($scan -ge 0 -and $lines[$scan] -match '^\s*\[.*\]\s*$') {
			$insertIndex = $scan
			$scan--
		}

		$indent = ([regex]::Match($lines[$i], '^\s*')).Value
		$docs = [System.Collections.Generic.List[string]]::new()
		$docs.Add("$indent/// <summary>")
		$docs.Add("$indent/// Provides the <c>$methodName</c> operation.")
		$docs.Add("$indent/// </summary>")
		foreach ($pn in $paramNames) {
			$docs.Add("$indent/// <param name=`"$pn`">The $pn.</param>")
		}

		if (($returnType -ne 'void') -and ($returnType -notmatch '^Task\s*$') -and ($returnType -notmatch '^Task<')) {
			if (($returnType -replace '\?', '') -eq 'bool') {
				$docs.Add("$indent/// <returns>True if the condition is met, otherwise false.</returns>")
			}
			else {
				$docs.Add("$indent/// <returns>The resulting value.</returns>")
			}
		}

		for ($k = 0; $k -lt $docs.Count; $k++) {
			$lines.Insert($insertIndex + $k, $docs[$k])
		}

		$i += $docs.Count
		if ($signatureEndLine -gt $i) {
			$i = $signatureEndLine + $docs.Count
		}
	}
}

function Add-MissingPrivateDeclarationSummaries {
	param([System.Collections.Generic.List[string]]$lines)

	function Convert-PrivateNameToPhrase {
		param([string]$name)
		if ([string]::IsNullOrWhiteSpace($name)) { return 'value' }
		$withSpaces = [regex]::Replace($name, '([a-z0-9])([A-Z])', '$1 $2')
		$withSpaces = [regex]::Replace($withSpaces, '[_\-]+', ' ')
		return $withSpaces.Trim().ToLowerInvariant()
	}

	function Get-PrivateSummaryText {
		param(
			[string]$line,
			[string]$declarationName,
			[bool]$isMethod,
			[bool]$isProperty
		)

		if ($isMethod) {
			return "Provides support for the <c>$declarationName</c> operation."
		}

		if ($isProperty) {
			return "Gets the current $((Convert-PrivateNameToPhrase -name $declarationName)) value."
		}

		$typeName = ''
		if ($line -match '^\s*private\s+(?:readonly\s+)?(?<t>[A-Za-z_][\w\.<>,\[\]\?]*)\s+') {
			$typeName = $matches['t']
		}

		$phrase = Convert-PrivateNameToPhrase -name $declarationName

		if ($typeName -match '^bool\??$') {
			return "Indicates whether $phrase."
		}

		if ($typeName -match '^(int|long|short|double|float|decimal|uint|ulong|ushort)\??$') {
			if ($phrase -match '^(number|count|total|max|min)\b') {
				return "$($phrase.Substring(0,1).ToUpperInvariant() + $phrase.Substring(1))."
			}
			return "Current $phrase value."
		}

		if ($typeName -match '^(IEnumerable<|List<|IList<|ICollection<|HashSet<|Dictionary<)') {
			return "Cached collection of $phrase."
		}

		if ($typeName -match '^string\??$') {
			if ($declarationName -match 'Name$') {
				return "Name used for $((Convert-PrivateNameToPhrase -name ($declarationName -replace 'Name$','')))."
			}
			return "Text value used for $phrase."
		}

		return "Cached value used for $phrase."
	}

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*private\s+') {
			continue
		}

		if ($lines[$i] -match '^\s*private\s+(class|interface|struct|enum|record)\b') {
			continue
		}

		$declarationName = '<unknown>'
		if ($lines[$i] -match '^\s*private\s+.*?\b(?<n>[A-Za-z_]\w*)\s*(\(|\{|=>|=|;|,)') {
			$declarationName = $matches['n']
		}

		$isMethod = $lines[$i] -match '^\s*private\s+.*\b[A-Za-z_]\w*\s*\('
		$isProperty = $lines[$i] -match '^\s*private\s+.*\b[A-Za-z_]\w*\s*(\{|=>)'
		$isAccessorOnly = $lines[$i] -match '^\s*private\s+(set|get|init)\b'
		$isControlFlow = $lines[$i] -match '^\s*private\s+(if|for|foreach|while|switch|return|throw|else)\b'
		if ($isAccessorOnly -or $isControlFlow) {
			continue
		}

		$docFound = $false
		$probe = $i - 1
		while ($probe -ge 0) {
			$trim = $lines[$probe].Trim()
			if ($trim -eq '') { $probe--; continue }
			if ($trim -match '^\[.*\]$') { $probe--; continue }
			if ($trim -match '^///') { $docFound = $true }
			break
		}

		if ($docFound) {
			continue
		}

		$insertIndex = $i
		$scan = $i - 1
		while ($scan -ge 0 -and $lines[$scan].Trim() -eq '') { $scan-- }
		while ($scan -ge 0 -and $lines[$scan] -match '^\s*\[.*\]\s*$') {
			$insertIndex = $scan
			$scan--
		}

		$indent = ([regex]::Match($lines[$i], '^\s*')).Value
		$summaryText = Get-PrivateSummaryText -line $lines[$i] -declarationName $declarationName -isMethod $isMethod -isProperty $isProperty
		$lines.Insert($insertIndex, "$indent/// <summary>$summaryText</summary>")
		$i += 1
	}
}

function Normalize-PrivateDeclarationSummariesSingleLine {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*private\s+') {
			continue
		}

		if ($lines[$i] -match '^\s*private\s+(class|interface|struct|enum|record|set|get|init)\b') {
			continue
		}

		$summaryStart = -1
		$summaryEnd = -1
		for ($j = $i - 1; $j -ge [Math]::Max(0, $i - 25); $j--) {
			$trimmed = $lines[$j].Trim()
			if ($trimmed -eq '') { continue }
			if ($trimmed -match '^\[.*\]$') { continue }

			if ($trimmed -match '^///\s*<summary>.*</summary>\s*$') {
				$summaryStart = $j
				$summaryEnd = $j
				break
			}

			if ($trimmed -match '^///\s*</summary>\s*$') {
				$summaryEnd = $j
				continue
			}

			if ($trimmed -match '^///\s*<summary>\s*$') {
				$summaryStart = $j
				break
			}

			if ($trimmed -match '^///') {
				continue
			}

			break
		}

		if ($summaryStart -lt 0 -or $summaryEnd -lt 0 -or $summaryStart -eq $summaryEnd) {
			continue
		}

		$textParts = [System.Collections.Generic.List[string]]::new()
		for ($k = $summaryStart + 1; $k -lt $summaryEnd; $k++) {
			if ($lines[$k] -match '^\s*///\s+(?!<)(?<txt>.+)$') {
				$textParts.Add($matches['txt'].Trim())
			}
		}

		$summaryText = ($textParts -join ' ').Trim()
		if ([string]::IsNullOrWhiteSpace($summaryText)) {
			continue
		}

		if ($summaryText -notmatch '[\.!\?:]$') {
			$summaryText = "$summaryText."
		}

		$indent = ([regex]::Match($lines[$summaryStart], '^\s*')).Value
		for ($k = $summaryEnd; $k -ge $summaryStart; $k--) {
			$lines.RemoveAt($k)
		}
		$lines.Insert($summaryStart, "$indent/// <summary>$summaryText</summary>")
		$i = [Math]::Max($i, $summaryStart)
	}
}

function Get-DeclarationEndLine {
	param(
		[System.Collections.Generic.List[string]]$lines,
		[int]$startIndex
	)

	$startLine = $lines[$startIndex]
	if ($startLine -match '=>\s*.+;\s*$' -or $startLine -match ';\s*$') {
		return $startIndex
	}

	$braceDepth = 0
	$started = $false
	for ($k = $startIndex; $k -lt $lines.Count; $k++) {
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

function Is-MemberDeclarationLine {
	param([string]$line)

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

function Ensure-BlankLineAfterDeclarations {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if (-not (Is-MemberDeclarationLine -line $lines[$i])) {
			continue
		}

		$endLine = Get-DeclarationEndLine -lines $lines -startIndex $i

		if ($endLine -ge $lines.Count - 1) {
			continue
		}

		$nextTrimmed = $lines[$endLine + 1].Trim()
		if ($nextTrimmed -eq '' -or $nextTrimmed -eq '}') {
			if ($endLine -gt $i) { $i = $endLine }
			continue
		}

		$insertIndent = ([regex]::Match($lines[$endLine], '^\s*')).Value
		$lines.Insert($endLine + 1, $insertIndent)
		if ($endLine -gt $i) { $i = $endLine + 1 }
	}
}

function Normalize-EventSubscribeSummariesStrict {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*\[EventSubscribe\("(?<evt>[^"]+)"\)\]') {
			continue
		}

		$evt = $matches['evt']
		$summaryStart = -1
		for ($j = $i - 1; $j -ge [Math]::Max(0, $i - 30); $j--) {
			if ($lines[$j] -match '^\s*///\s*<summary>') {
				$summaryStart = $j
				break
			}
			if ($lines[$j].Trim() -ne '' -and $lines[$j] -notmatch '^\s*///' -and $lines[$j] -notmatch '^\s*\[') {
				break
			}
		}

		if ($summaryStart -lt 0) {
			continue
		}

		$indent = ([regex]::Match($lines[$summaryStart], '^\s*')).Value
		$replacement = "$indent/// <summary>An event handler responding to <c>$evt</c> for handling the event.</summary>"

		if ($lines[$summaryStart] -match '^\s*///\s*<summary>.*</summary>\s*$') {
			$lines[$summaryStart] = $replacement
			continue
		}

		$summaryEnd = -1
		for ($k = $summaryStart + 1; $k -lt [Math]::Min($lines.Count, $summaryStart + 30); $k++) {
			if ($lines[$k] -match '^\s*///\s*</summary>\s*$') {
				$summaryEnd = $k
				break
			}
		}

		if ($summaryEnd -lt 0) { continue }

		for ($k = $summaryEnd; $k -ge $summaryStart; $k--) {
			$lines.RemoveAt($k)
		}
		$lines.Insert($summaryStart, $replacement)
	}
}

function Remove-RedundantEventSubscribeRemarks {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*\[EventSubscribe\("(?<evt>[^"]+)"\)\]') {
			continue
		}

		$remarksStart = -1
		$remarksEnd = -1
		$hasRedundantLine = $false
		$hasOtherText = $false

		for ($j = $i - 1; $j -ge [Math]::Max(0, $i - 20); $j--) {
			if ($lines[$j] -match '^\s*///\s*<remarks>\s*$') {
				$remarksStart = $j
				break
			}

			if ($lines[$j] -notmatch '^\s*///') {
				break
			}
		}

		if ($remarksStart -lt 0) {
			continue
		}

		for ($j = $remarksStart + 1; $j -lt [Math]::Min($lines.Count, $i); $j++) {
			if ($lines[$j] -match '^\s*///\s*</remarks>\s*$') {
				$remarksEnd = $j
				break
			}

			if ($lines[$j] -match '^\s*///\s+(?!<)(?<txt>.+?)\s*$') {
				$text = $matches['txt'].Trim()
				if ($text -match '^This is performed during the <c>[^<]+</c> event\.?$') {
					$hasRedundantLine = $true
				}
				elseif ($text -ne '') {
					$hasOtherText = $true
				}
			}
		}

		if ($remarksEnd -gt $remarksStart -and $hasRedundantLine -and -not $hasOtherText) {
			for ($k = $remarksEnd; $k -ge $remarksStart; $k--) {
				$lines.RemoveAt($k)
			}
			$i = [Math]::Max(0, $i - ($remarksEnd - $remarksStart + 1))
		}
	}
}

function Remove-IntermediateWrappedDocPeriods {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count - 1; $i++) {
		if ($lines[$i] -match '^\s*///\s+(?!<)(?<txt>.+?)\s*$' -and $matches['txt'] -match '\.$') {
			if ($lines[$i + 1] -match '^\s*///\s+(?!<).+$' -or $lines[$i + 1] -match '^\s*///\s*<(c|see|paramref|typeparamref)\b.*$') {
				$lines[$i] = $lines[$i] -replace '\.\s*$', ''
			}
		}
	}
}

function Remove-TrailingPunctuationAfterXmlDocTag {
	param([string]$line)

	$line = $line -replace '^(\s*///\s*</?[^>]+>)\s*\.\s*$', '$1'
	$line = $line -replace '^(\s*///\s*<[^>]+>.*</[^>]+>)\s*\.\s*$', '$1'
	return $line
}

function Normalize-BoolParamWording {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^(?<indent>\s*)///\s*<param\s+name="(?<param>[^"]+)">(?<text>.*)</param>\s*$') {
			continue
		}

		$paramName = $matches['param']
		$text = $matches['text'].Trim()
		$indent = $matches['indent']

		if ($text -notmatch '^(?i)A\s+flag\s+to\s+indicate\s+that\s+') {
			continue
		}

		$isBoolParam = $false
		for ($j = $i + 1; $j -lt [Math]::Min($lines.Count, $i + 25); $j++) {
			if ($lines[$j] -match '^\s*(public|protected|internal|private)\s+(?<mods>(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|new\s+|async\s+|extern\s+|unsafe\s+|partial\s+)*)?(?<rtype>[A-Za-z_][\w\.<>,\[\]\?]*)\s+(?<name>[A-Za-z_]\w*)\s*\((?<params>.*)\)\s*(?:\{.*\}|\{|=>|;)\s*$') {
				$paramsSig = $matches['params']
				$parts = Split-TopLevelParameters -parameterList $paramsSig
				foreach ($part in $parts) {
					$p = ($part -replace '=.*$', '').Trim()
					if ($p -match '^(?:in\s+|ref\s+|out\s+)?(?<type>bool\??)\s+(?<name>[A-Za-z_]\w*)$') {
						if ($matches['name'] -eq $paramName) {
							$isBoolParam = $true
							break
						}
					}
				}
				break
			}

			if ($lines[$j].Trim() -ne '' -and $lines[$j] -notmatch '^\s*///' -and $lines[$j] -notmatch '^\s*\[') {
				break
			}
		}

		if ($isBoolParam) {
			$updated = $text -replace '^(?i)A\s+flag\s+to\s+indicate\s+that\s+', 'A value specifying whether '
			$lines[$i] = "$indent/// <param name=`"$paramName`">$updated</param>"
		}
	}
}

function Convert-ToSentenceCase {
	param([string]$text)

	if ([string]::IsNullOrWhiteSpace($text)) {
		return $text
	}

	$index = -1
	for ($i = 0; $i -lt $text.Length; $i++) {
		if ([char]::IsLetter($text[$i])) {
			$index = $i
			break
		}
	}

	if ($index -lt 0) {
		return $text
	}

	$chars = $text.ToCharArray()
	$chars[$index] = [char]::ToUpperInvariant($chars[$index])
	return -join $chars
}

function Ensure-DocTextStartsWithCapitalLetter {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		$lines[$i] = $lines[$i] -replace '<C>', '<c>' -replace '</C>', '</c>'

		if ($lines[$i] -match '^(?<indent>\s*)///\s*<(?<tag>summary|remarks|param|returns|value|exception|para)(?<attrs>[^>]*)>(?<text>[^<].*?)(?<close></\k<tag>>\s*)$') {
			$indent = $matches['indent']
			$tag = $matches['tag']
			$attrs = $matches['attrs']
			$text = Convert-ToSentenceCase -text $matches['text']
			$close = $matches['close']
			$lines[$i] = "$indent/// <$tag$attrs>$text$close"
			continue
		}

		if ($lines[$i] -match '^(?<indent>\s*)///\s+(?!<)(?<text>.+)$') {
			if ($matches['text'] -match '<[^>]+>') {
				continue
			}

			# Do not force capitalization on wrapped continuation lines.
			if ($i -gt 0 -and $lines[$i - 1] -match '^\s*///\s+(?!<).+$') {
				continue
			}

			$indent = $matches['indent']
			$text = Convert-ToSentenceCase -text $matches['text']
			$lines[$i] = "$indent/// $text"
		}
	}
}

function Fix-NonVoidNoReturnValueTags {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*///\s*<returns>\s*No return value\.\s*</returns>\s*$') {
			continue
		}

		$returnType = ''
		for ($j = $i + 1; $j -lt [Math]::Min($lines.Count, $i + 20); $j++) {
			if ($lines[$j] -match '^\s*(public|protected|internal|private)\s+(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|new\s+|async\s+|extern\s+|unsafe\s+|partial\s+)*(?<rtype>[A-Za-z_][\w\.\<\>\[\]\?,]*)\s+(?<name>[A-Za-z_]\w*)\s*\(') {
				$returnType = $matches['rtype']
				break
			}

			if ($lines[$j].Trim() -ne '' -and $lines[$j] -notmatch '^\s*///' -and $lines[$j] -notmatch '^\s*\[') {
				break
			}
		}

		if ([string]::IsNullOrWhiteSpace($returnType) -or $returnType -eq 'void') {
			continue
		}

		if (($returnType -replace '\?', '') -eq 'bool') {
			$indent = ([regex]::Match($lines[$i], '^\s*')).Value
			$lines[$i] = "$indent/// <returns>True if the condition is met, otherwise false.</returns>"
			continue
		}

		$crefType = $returnType -replace '\?', ''
		$indent = ([regex]::Match($lines[$i], '^\s*')).Value
		$lines[$i] = "$indent/// <returns>The <see cref=`"$crefType`"/> value.</returns>"
	}
}

function Fill-EmptyParamTags {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -match '^(?<indent>\s*)///\s*<param\s+name="(?<pn>[^"]+)">\s*</param>\s*$') {
			$indent = $matches['indent']
			$pn = $matches['pn']
			$lines[$i] = "$indent/// <param name=`"$pn`">The $pn.</param>"
		}
	}
}

function Normalize-GenericReturnsText {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		$lines[$i] = $lines[$i] -replace '<returns>\s*Provides\s+the\s+(<see\s+cref="[^"]+"\s*/>)\s+value\.\s*</returns>', '<returns>The $1 value.</returns>'
		$lines[$i] = $lines[$i] -replace '<returns>\s*Provides\s+the\s+(<see\s+cref="[^"]+">[^<]*</see>)\s+value\.\s*</returns>', '<returns>The $1 value.</returns>'
		$lines[$i] = $lines[$i] -replace '<returns>\s*Provides\s+the\s+resulting\s+value\.\s*</returns>', '<returns>The resulting value.</returns>'
	}
}

function Normalize-TypeAndMethodSummaryLeadWords {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*///\s*<summary>') {
			continue
		}

		$summaryStart = $i
		$summaryEnd = -1
		$summaryText = ''
		$contentLine = -1

		if ($lines[$i] -match '^\s*///\s*<summary>(?<txt>.*?)</summary>\s*$') {
			$summaryEnd = $i
			$summaryText = $matches['txt'].Trim()
		}
		else {
			for ($j = $i + 1; $j -lt [Math]::Min($lines.Count, $i + 30); $j++) {
				if ($lines[$j] -match '^\s*///\s*</summary>\s*$') {
					$summaryEnd = $j
					break
				}
			}
			if ($summaryEnd -lt 0) { continue }

			$parts = @()
			for ($j = $summaryStart + 1; $j -lt $summaryEnd; $j++) {
				if ($lines[$j] -match '^\s*///\s+(?!<)(?<txt>.+)$') {
					if ($contentLine -lt 0) { $contentLine = $j }
					$parts += $matches['txt'].Trim()
				}
			}
			$summaryText = ($parts -join ' ').Trim()
		}

		if ([string]::IsNullOrWhiteSpace($summaryText)) {
			continue
		}

		$nextDecl = -1
		for ($j = $summaryEnd + 1; $j -lt [Math]::Min($lines.Count, $summaryEnd + 20); $j++) {
			$t = $lines[$j].Trim()
			if ($t -eq '' -or $t -match '^\[' -or $t -match '^///') { continue }
			$nextDecl = $j
			break
		}
		if ($nextDecl -lt 0) { continue }

		$newText = $null
		$firstWordMatch = [regex]::Match($summaryText, '^\s*(?<w>[A-Za-z]+)\b')
		$firstWord = if ($firstWordMatch.Success) { $firstWordMatch.Groups['w'].Value } else { '' }

		if ($lines[$nextDecl] -match '^\s*(public|protected|internal|private)?\s*(?:abstract\s+|sealed\s+|static\s+|partial\s+)*\b(class|struct|enum|record)\s+') {
			if ($firstWord -notin @('Represents', 'Provides', 'Determines')) {
				$body = ($summaryText -replace '\.$', '').Trim()
				$body = $body -replace '^(Gets or sets|Gets)\s+', ''
				$body = $body -replace '^the\s+represents\s+', ''
				$body = $body -replace '^represents\s+', ''
				if ($body.Length -gt 0) {
					$body = $body.Substring(0,1).ToLowerInvariant() + $body.Substring(1)
				}
				$newText = "Represents $body."
			}
		}
		elseif ($lines[$nextDecl] -match '^\s*(public|protected|internal|private)\s+(?:static\s+|virtual\s+|override\s+|abstract\s+|sealed\s+|new\s+|async\s+|extern\s+|unsafe\s+|partial\s+)*[A-Za-z_][\w\.<>,\[\]\?\s]*\s+[A-Za-z_]\w*\s*\(') {
			if ($summaryText -notmatch '^An event handler responding to <c>') {
				$isThirdPerson = $firstWord -match '^(Is|Has|Does)$' -or $firstWord -match '.+s$'
				if (-not $isThirdPerson) {
					$body = ($summaryText -replace '\.$', '').Trim()
					if ($body.Length -gt 0) {
						$body = $body.Substring(0,1).ToLowerInvariant() + $body.Substring(1)
					}
					$body = $body -replace '^returns\s+', ''
					$newText = "Provides $body."
				}
			}
		}

		if ([string]::IsNullOrWhiteSpace($newText)) {
			continue
		}

		if ($summaryStart -eq $summaryEnd) {
			$indent = ([regex]::Match($lines[$summaryStart], '^\s*')).Value
			$lines[$summaryStart] = "$indent/// <summary>$newText</summary>"
		}
		else {
			if ($contentLine -lt 0) {
				$contentLine = $summaryStart + 1
			}
			$indent = ([regex]::Match($lines[$contentLine], '^\s*')).Value
			$lines[$contentLine] = "$indent/// $newText"
			for ($k = $summaryEnd - 1; $k -gt $contentLine; $k--) {
				if ($lines[$k] -match '^\s*///\s+(?!<).+$') {
					$lines.RemoveAt($k)
					$summaryEnd--
				}
			}
		}
	}
}

function Normalize-ConstructorSummaries {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		$constructorSignature = $lines[$i]
		$signatureEndLine = $i

		if ($constructorSignature -match '^\s*(public|protected|internal|private)\s+' -and $constructorSignature.Contains('(') -and $constructorSignature -notmatch '\)\s*(?:\{|=>\s*.*;|;|:)\s*$') {
			for ($join = $i + 1; $join -lt [Math]::Min($lines.Count, $i + 12); $join++) {
				$constructorSignature = "$constructorSignature $($lines[$join].Trim())"
				if ($lines[$join] -match '\)\s*(?:\{|=>\s*.*;|;|:)\s*$') {
					$signatureEndLine = $join
					break
				}
			}
		}

		if ($constructorSignature -notmatch '^\s*(public|protected|internal|private)\s+(?:extern\s+|unsafe\s+|partial\s+|static\s+)*(?<name>[A-Za-z_]\w*)\s*\((?<params>.*)\)\s*(?:\{|=>\s*.*;|;|:)\s*$') {
			continue
		}

		$ctorName = $matches['name']
		$paramsText = $matches['params'].Trim()
		$hasParameters = -not [string]::IsNullOrWhiteSpace(($paramsText -replace '\s', ''))

		$targetSummaryText = if ($hasParameters) {
			"Initialises a new instance of the <see cref=`"$ctorName`"/> class with the specified parameters."
		}
		else {
			"Initialises a new instance of the <see cref=`"$ctorName`"/> class."
		}

		$docLines = [System.Collections.Generic.List[string]]::new()
		$summaryStart = -1
		$summaryEnd = -1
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

		for ($j = $i - 1; $j -ge [Math]::Max(0, $i - 40); $j--) {
			if ($lines[$j] -match '^\s*///\s*<summary>\s*$' ) {
				$summaryStart = $j
				for ($k = $j + 1; $k -lt [Math]::Min($lines.Count, $i); $k++) {
					if ($lines[$k] -match '^\s*///\s*</summary>\s*$') {
						$summaryEnd = $k
						break
					}
				}
				break
			}

			if ($lines[$j] -match '^\s*///\s*<summary>.*</summary>\s*$') {
				$summaryStart = $j
				$summaryEnd = $j
				break
			}

			if ($lines[$j].Trim() -ne '' -and $lines[$j] -notmatch '^\s*///' -and $lines[$j] -notmatch '^\s*\[') {
				break
			}
		}

		if ($summaryStart -ge 0 -and $summaryEnd -ge 0) {
			if ($summaryStart -eq $summaryEnd) {
				$indent = ([regex]::Match($lines[$summaryStart], '^\s*')).Value
				$lines[$summaryStart] = "$indent/// <summary>$targetSummaryText</summary>"
			}
			else {
				$contentLine = -1
				for ($k = $summaryStart + 1; $k -lt $summaryEnd; $k++) {
					if ($lines[$k] -match '^(?<indent>\s*)///\s+(?!<).+$') {
						$contentLine = $k
						$indent = $matches['indent']
						$lines[$k] = "$indent/// $targetSummaryText"
						break
					}
				}

				if ($contentLine -lt 0) {
					$indent = ([regex]::Match($lines[$summaryStart], '^\s*')).Value
					$lines.Insert($summaryStart + 1, "$indent/// $targetSummaryText")
					$contentLine = $summaryStart + 1
					$summaryEnd++
				}

				for ($k = $summaryEnd - 1; $k -gt $contentLine; $k--) {
					if ($lines[$k] -match '^\s*///\s+(?!<).+$') {
						$lines.RemoveAt($k)
						$summaryEnd--
					}
				}
			}
		}
		else {
			$insertIndex = $i
			$scan = $i - 1
			while ($scan -ge 0 -and $lines[$scan].Trim() -eq '') { $scan-- }
			while ($scan -ge 0 -and $lines[$scan] -match '^\s*\[.*\]\s*$') {
				$insertIndex = $scan
				$scan--
			}

			$indent = ([regex]::Match($lines[$i], '^\s*')).Value
			$lines.Insert($insertIndex, "$indent/// </summary>")
			$lines.Insert($insertIndex, "$indent/// $targetSummaryText")
			$lines.Insert($insertIndex, "$indent/// <summary>")
			$i += 3
		}

		if ($signatureEndLine -gt $i) {
			$i = $signatureEndLine
		}
	}
}

function Ensure-SingleLineXmlDocTagPunctuation {
	param([string]$line)

	if ($line -match '^(?<open>\s*///\s*<(?<openTag>summary|remarks|param|returns|value|exception)[^>]*>)(?<text>.*?)(?<close></(?<closeTag>summary|remarks|param|returns|value|exception)>\s*)$') {
		if ($matches['openTag'] -eq $matches['closeTag']) {
			$text = $matches['text'].Trim()
			if ($text -ne '' -and $text -notmatch '[\.!\?:]$') {
				return "$($matches['open'])$text.$($matches['close'])"
			}
		}
	}

	return $line
}

function Convert-ToVerbLedSummaryLine {
	param([string]$line)

	if ($line -match '^(\s*///\s+)The\s+(?:<c>[^<]+</c>|\w+)\s+(property|method)\s+(?<rest>.+)$') {
		$prefix = $matches[1]
		$rest = $matches['rest'].Trim()
		if ($rest.Length -gt 0) {
			$rest = $rest.Substring(0, 1).ToUpper() + $rest.Substring(1)
			return "$prefix$rest"
		}
	}

	return $line
}

function Remove-LegacyAttributeRemarks {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = $lines.Count - 1; $i -ge 0; $i--) {
		if ($lines[$i] -match '^\s*///\s*<remarks>\s*Valid parent types:.*</remarks>\s*$' -or
			$lines[$i] -match '^\s*///\s*<remarks>\s*Model associations:.*</remarks>\s*$' -or
			$lines[$i] -match '^\s*///\s*<remarks>\s*Minimum time step permitted:.*</remarks>\s*$') {
			$lines.RemoveAt($i)
		}
	}
}

function Remove-AttributeDerivedClassRemarks {
	param([System.Collections.Generic.List[string]]$lines)

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*///\s*<remarks>\s*$') {
			continue
		}

		$end = -1
		for ($j = $i + 1; $j -lt $lines.Count; $j++) {
			if ($lines[$j] -match '^\s*///\s*</remarks>\s*$') {
				$end = $j
				break
			}
			if ($lines[$j] -notmatch '^\s*///') {
				break
			}
		}

		if ($end -lt 0) {
			continue
		}

		$block = ($lines[$i..$end] -join "`n")
		if ($block -notmatch 'Using this component in the APSIM simulation tree structure|This component must be added as a child of|There can only be a single instance of this component|See also:') {
			continue
		}

		for ($k = $end; $k -ge $i; $k--) {
			$lines.RemoveAt($k)
		}
		$i = [Math]::Max(-1, $i - 1)
	}
}

foreach ($file in $files) {
	$lines = [System.Collections.Generic.List[string]]::new()
	$lines.AddRange([string[]][System.IO.File]::ReadAllLines($file.FullName))

	for ($i = 0; $i -lt $lines.Count; $i++) {
		$line = $lines[$i]
		$line = Remove-TrailingPunctuationAfterXmlDocTag -line $line
		$line = Ensure-SingleLineXmlDocTagPunctuation -line $line
		$line = Convert-ToVerbLedSummaryLine -line $line

		$line = $line -replace '/// <summary>This activity ', '/// <summary>Represents an activity that '
		$line = $line -replace '/// <summary>An activity to ', '/// <summary>Represents an activity that '
		$line = $line -replace '/// <summary>Activity to ', '/// <summary>Represents an activity to '
		$line = $line -replace '///\s+Raised when ', '/// Occurs when '
		$line = $line -replace '///\s+Method to ', '/// '
		$line = $line -replace '///\s+A method to ', '/// '

		if ($line -match '^(\s*///\s*<summary>)(?<text>[^<]+)(</summary>)\s*$') {
			$text = $matches['text'].Trim()
			if ($text -ne '' -and $text -notmatch '[\.!\?:]$') {
				$indent = ([regex]::Match($line, '^\s*')).Value
				$line = "$indent/// <summary>$text.</summary>"
			}
		}

		if ($line -match '^\s*///\s*<returns>\s*</returns>\s*$') {
			$line = ($line -replace '<returns>\s*</returns>', '<returns>No return value.</returns>')
		}

		$line = Remove-TrailingPunctuationAfterXmlDocTag -line $line
		$lines[$i] = $line
	}

	Remove-IntermediateWrappedDocPeriods -lines $lines
	Ensure-PeriodBeforeClosingXmlDocTags -lines $lines

	for ($i = 0; $i -lt $lines.Count; $i++) {
		if ($lines[$i] -notmatch '^\s*\[EventSubscribe\("(?<evt>[^"]+)"\)\]') {
			continue
		}

		$evt = $matches['evt']
		$summaryStart = -1
		for ($j = $i - 1; $j -ge [Math]::Max($i - 20, 0); $j--) {
			if ($lines[$j] -match '^\s*///\s*<summary>') {
				$summaryStart = $j
				break
			}
		}
		if ($summaryStart -lt 0) { continue }

		if ($lines[$summaryStart] -match '^\s*///\s*<summary>An event handler(?<tail>.*?)(</summary>)\s*$') {
			$tail = $matches['tail'].Trim()
			$tail = $tail -replace '^responding to\s+<c>[^<]+</c>\s+to\s*', ''
			$tail = $tail -replace '^responding to\s+<c>[^<]+</c>\s+for\s*', ''
			$tail = $tail -replace '^responding to the subscribed event to\s*', ''
			$tail = $tail -replace '^responding to the subscribed event for\s*', ''
			$tail = $tail -replace '^allowing\s+for\s+', ''
			$tail = $tail -replace '^allowing\s+', ''
			$tail = $tail -replace '^to\s+', ''
			$tail = $tail -replace '^for\s+', ''
			if ([string]::IsNullOrWhiteSpace($tail)) { $tail = 'handle the event.' }
			elseif ($tail -notmatch '[\.!\?:]$') { $tail = "$tail." }
			$indent = ([regex]::Match($lines[$summaryStart], '^\s*')).Value
			$lines[$summaryStart] = "$indent/// <summary>An event handler responding to <c>$evt</c> for $tail</summary>"
			continue
		}

		$summaryEnd = -1
		for ($k = $summaryStart; $k -lt [Math]::Min($i, $summaryStart + 20); $k++) {
			if ($lines[$k] -match '^\s*///\s*</summary>') { $summaryEnd = $k; break }
		}
		if ($summaryEnd -lt 0) { continue }

		$contentLine = -1
		$tail = ''
		for ($k = $summaryStart + 1; $k -lt $summaryEnd; $k++) {
			if ($lines[$k] -match '^\s*///\s+(?!<)(?<txt>.+)$') {
				$contentLine = $k
				$tail = $matches['txt'].Trim()
				break
			}
		}
		if ($contentLine -lt 0) { continue }

		$tail = $tail -replace '^An event handler\s+', ''
		$tail = $tail -replace '^responding to\s+<c>[^<]+</c>\s+to\s*', ''
		$tail = $tail -replace '^responding to\s+<c>[^<]+</c>\s+for\s*', ''
		$tail = $tail -replace '^responding to the subscribed event to\s*', ''
		$tail = $tail -replace '^responding to the subscribed event for\s*', ''
		$tail = $tail -replace '^allowing\s+for\s+', ''
		$tail = $tail -replace '^allowing\s+', ''
		$tail = $tail -replace '^to\s+', ''
		$tail = $tail -replace '^for\s+', ''
		if ([string]::IsNullOrWhiteSpace($tail)) { $tail = 'handle the event.' }
		elseif ($tail -notmatch '[\.!\?:]$') { $tail = "$tail." }

		$indent = ([regex]::Match($lines[$contentLine], '^\s*')).Value
		$lines[$contentLine] = "$indent/// An event handler responding to <c>$evt</c> for $tail"
	}

	# Event-summary rewrites may introduce punctuation before wrapped continuation lines.
	Remove-IntermediateWrappedDocPeriods -lines $lines
	Ensure-PeriodBeforeClosingXmlDocTags -lines $lines
	Fill-EmptyParamTags -lines $lines
	Normalize-GenericReturnsText -lines $lines
	Add-MissingPrivateDeclarationSummaries -lines $lines
	Normalize-PrivateDeclarationSummariesSingleLine -lines $lines
Ensure-BlankLineAfterDeclarations -lines $lines
	Add-DocsForUndocumentedMethods -lines $lines
	Normalize-TypeAndMethodSummaryLeadWords -lines $lines
	Normalize-PropertySummariesGets -lines $lines
	Normalize-BoolPropertySummaries -lines $lines
	Normalize-EventSubscribeSummariesStrict -lines $lines
	Fix-NonVoidNoReturnValueTags -lines $lines
	Ensure-MethodParamAndReturnsDocs -lines $lines
	Normalize-BoolParamWording -lines $lines
	Normalize-BoolReturnsWording -lines $lines
	Normalize-TimeStepWording -lines $lines
	Ensure-DocTextStartsWithCapitalLetter -lines $lines

	Remove-LegacyAttributeRemarks -lines $lines
	Remove-AttributeDerivedClassRemarks -lines $lines
	Remove-TypeLevelConstructorRemarksAndReturns -lines $lines
	Remove-RedundantEventSubscribeRemarks -lines $lines
	Normalize-ConstructorSummaries -lines $lines

	[System.IO.File]::WriteAllLines($file.FullName, $lines, $utf8NoBom)
}

"Updated $($files.Count) files in $TargetFolder"
