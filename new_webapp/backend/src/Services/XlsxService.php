<?php
declare(strict_types=1);

namespace App\Services;

use DOMDocument;
use DOMElement;
use DOMXPath;
use RuntimeException;
use ZipArchive;

/**
 * Đọc và tạo file Excel (.xlsx) thuần PHP 8.1+ (chỉ dùng ZipArchive + DOM/XML, không cần Composer).
 */
final class XlsxService
{
    private const MAIN_NS = 'http://schemas.openxmlformats.org/spreadsheetml/2006/main';
    private const REL_NS = 'http://schemas.openxmlformats.org/officeDocument/2006/relationships';

    /**
     * Đọc Sheet đầu tiên của file .xlsx thành danh sách cột chuẩn và mảng dòng dữ liệu.
     *
     * @return array{headers: array<int, string>, rows: array<int, array<string, string>>}
     */
    public static function parseXlsx(string $filePath): array
    {
        $zip = new ZipArchive();
        if ($zip->open($filePath) !== true) {
            throw new RuntimeException('Không thể mở file Excel (.xlsx). Vui lòng kiểm tra file không bị hỏng hoặc đặt mật khẩu.');
        }

        try {
            $sharedStrings = self::readSharedStrings($zip);
            $dateStyleIndices = self::readDateStyleIndices($zip);
            $sheetEntry = self::resolveFirstSheetPath($zip);
            $sheetXml = $zip->getFromName($sheetEntry);
            if (!is_string($sheetXml) || $sheetXml === '') {
                throw new RuntimeException('Không tìm thấy dữ liệu trang tính (worksheet) đầu tiên trong file Excel.');
            }
        } finally {
            $zip->close();
        }

        $dom = new DOMDocument();
        if (!@$dom->loadXML($sheetXml)) {
            throw new RuntimeException('Cấu trúc XML của trang tính Excel không hợp lệ.');
        }

        $xpath = new DOMXPath($dom);
        $xpath->registerNamespace('s', self::MAIN_NS);

        $matrix = [];
        $rowNodes = $xpath->query('//s:sheetData/s:row');
        if ($rowNodes !== false) {
            foreach ($rowNodes as $rowNode) {
                if (!($rowNode instanceof DOMElement)) {
                    continue;
                }
                $rowArr = [];
                $colCursor = 0;
                $cNodes = $xpath->query('./s:c', $rowNode);
                if ($cNodes !== false) {
                    foreach ($cNodes as $cNode) {
                        if (!($cNode instanceof DOMElement)) {
                            continue;
                        }
                        $ref = trim($cNode->getAttribute('r'));
                        if ($ref !== '' && preg_match('/^([A-Za-z]+)\d+$/', $ref, $m) === 1) {
                            $colIdx = self::columnLettersToIndex($m[1]);
                        } else {
                            $colIdx = $colCursor;
                        }
                        $colCursor = $colIdx + 1;

                        $rowArr[$colIdx] = self::extractCellValue($xpath, $cNode, $sharedStrings, $dateStyleIndices);
                    }
                }
                if (empty($rowArr)) {
                    continue;
                }
                $maxCol = max(array_keys($rowArr));
                $normalized = [];
                $hasContent = false;
                for ($c = 0; $c <= $maxCol; $c++) {
                    $val = trim((string) ($rowArr[$c] ?? ''));
                    if ($val !== '') {
                        $hasContent = true;
                    }
                    $normalized[] = $val;
                }
                if ($hasContent) {
                    $matrix[] = $normalized;
                }
            }
        }

        if (count($matrix) < 2) {
            return [
                'headers' => $matrix[0] ?? [],
                'rows' => [],
            ];
        }

        $rawHeaders = $matrix[0];
        $headers = [];
        foreach ($rawHeaders as $idx => $h) {
            $clean = preg_replace('/^\x{FEFF}/u', '', (string) $h) ?? (string) $h;
            $clean = mb_strtolower(trim($clean), 'UTF-8');
            $headers[$idx] = $clean;
        }

        $rows = [];
        for ($r = 1; $r < count($matrix); $r++) {
            $cols = $matrix[$r];
            $obj = [];
            $nonEmpty = false;
            foreach ($headers as $idx => $hKey) {
                if ($hKey === '') {
                    continue;
                }
                $val = trim((string) ($cols[$idx] ?? ''));
                if ($val !== '') {
                    $nonEmpty = true;
                }
                $obj[$hKey] = $val;
            }
            if ($nonEmpty) {
                $rows[] = $obj;
            }
        }

        return [
            'headers' => array_values(array_filter($headers, static fn (string $h): bool => $h !== '')),
            'rows' => $rows,
        ];
    }

    /**
     * Xuất file Excel (.xlsx) mẫu chuẩn với dòng tiêu đề in đậm + dữ liệu ví dụ.
     *
     * @param array<int, string> $headers
     * @param array<int, array<int, string|int|float|null>> $rows
     */
    public static function buildXlsx(array $headers, array $rows, string $sheetTitle = 'Import_Ho_So'): string
    {
        $tmpFile = tempnam(sys_get_temp_dir(), 'cnhq_xlsx_');
        if ($tmpFile === false) {
            throw new RuntimeException('Không thể tạo file tạm .xlsx.');
        }

        $zip = new ZipArchive();
        if ($zip->open($tmpFile, ZipArchive::CREATE | ZipArchive::OVERWRITE) !== true) {
            @unlink($tmpFile);
            throw new RuntimeException('Không thể khởi tạo file .xlsx.');
        }

        $safeTitle = preg_replace('/[\\\\\\/?*\\[\\]:]/', '_', $sheetTitle) ?: 'Sheet1';
        $safeTitle = mb_substr($safeTitle, 0, 31, 'UTF-8');

        $contentTypes = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
            . '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>'
            . '<Default Extension="xml" ContentType="application/xml"/>'
            . '<Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>'
            . '<Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>'
            . '<Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>'
            . '</Types>';

        $rootRels = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
            . '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>'
            . '</Relationships>';

        $wbRels = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
            . '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>'
            . '<Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>'
            . '</Relationships>';

        $workbookXml = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">'
            . '<sheets><sheet name="' . self::xmlEsc($safeTitle) . '" sheetId="1" r:id="rId1"/></sheets>'
            . '</workbook>';

        // Style 0 = mặc định (viền mỏng), Style 1 = header (in đậm, nền xanh nhạt, viền mỏng)
        $stylesXml = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">'
            . '<fonts count="2">'
            . '<font><sz val="11"/><name val="Calibri"/></font>'
            . '<font><b/><sz val="11"/><color rgb="FF1E293B"/><name val="Calibri"/></font>'
            . '</fonts>'
            . '<fills count="3">'
            . '<fill><patternFill patternType="none"/></fill>'
            . '<fill><patternFill patternType="gray125"/></fill>'
            . '<fill><patternFill patternType="solid"><fgColor rgb="FFDBEAFE"/></patternFill></fill>'
            . '</fills>'
            . '<borders count="2">'
            . '<border><left/><right/><top/><bottom/><diagonal/></border>'
            . '<border><left style="thin"><color rgb="FFCBD5E1"/></left><right style="thin"><color rgb="FFCBD5E1"/></right><top style="thin"><color rgb="FFCBD5E1"/></top><bottom style="thin"><color rgb="FFCBD5E1"/></bottom><diagonal/></border>'
            . '</borders>'
            . '<cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>'
            . '<cellXfs count="2">'
            . '<xf numFmtId="49" fontId="0" fillId="0" borderId="1" xfId="0" applyNumberFormat="1" applyBorder="1"/>'
            . '<xf numFmtId="49" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment vertical="center"/></xf>'
            . '</cellXfs>'
            . '</styleSheet>';

        // Tính độ rộng từng cột dựa theo độ dài header & sample
        $colsXml = '<cols>';
        foreach ($headers as $cIdx => $h) {
            $maxLen = mb_strlen((string) $h, 'UTF-8');
            foreach ($rows as $r) {
                $v = (string) ($r[$cIdx] ?? '');
                $maxLen = max($maxLen, min(42, mb_strlen($v, 'UTF-8')));
            }
            $width = max(14, min(45, $maxLen + 4));
            $colNum = $cIdx + 1;
            $colsXml .= '<col min="' . $colNum . '" max="' . $colNum . '" width="' . $width . '" customWidth="1"/>';
        }
        $colsXml .= '</cols>';

        $sheetRowsXml = '';
        $allRows = array_merge([$headers], $rows);
        foreach ($allRows as $rIdx => $rowVals) {
            $rowNumber = $rIdx + 1;
            $styleIdx = $rIdx === 0 ? 1 : 0;
            $heightAttr = $rIdx === 0 ? ' ht="24" customHeight="1"' : '';
            $sheetRowsXml .= '<row r="' . $rowNumber . '"' . $heightAttr . '>';
            foreach ($headers as $cIdx => $_) {
                $colRef = self::indexToColumnLetters($cIdx) . $rowNumber;
                $val = (string) ($rowVals[$cIdx] ?? '');
                $sheetRowsXml .= '<c r="' . $colRef . '" t="inlineStr" s="' . $styleIdx . '"><is><t xml:space="preserve">'
                    . self::xmlEsc($val)
                    . '</t></is></c>';
            }
            $sheetRowsXml .= '</row>';
        }

        $sheetXml = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">'
            . '<sheetViews><sheetView workbookViewId="0"><pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews>'
            . $colsXml
            . '<sheetData>' . $sheetRowsXml . '</sheetData>'
            . '</worksheet>';

        $zip->addFromString('[Content_Types].xml', $contentTypes);
        $zip->addFromString('_rels/.rels', $rootRels);
        $zip->addFromString('xl/workbook.xml', $workbookXml);
        $zip->addFromString('xl/_rels/workbook.xml.rels', $wbRels);
        $zip->addFromString('xl/styles.xml', $stylesXml);
        $zip->addFromString('xl/worksheets/sheet1.xml', $sheetXml);
        $zip->close();

        $binary = (string) file_get_contents($tmpFile);
        @unlink($tmpFile);
        return $binary;
    }

    /** @return array<int, string> */
    private static function readSharedStrings(ZipArchive $zip): array
    {
        $xml = $zip->getFromName('xl/sharedStrings.xml');
        if (!is_string($xml) || $xml === '') {
            return [];
        }
        $dom = new DOMDocument();
        if (!@$dom->loadXML($xml)) {
            return [];
        }
        $xpath = new DOMXPath($dom);
        $xpath->registerNamespace('s', self::MAIN_NS);
        $strings = [];
        $siNodes = $xpath->query('//s:si');
        if ($siNodes !== false) {
            foreach ($siNodes as $si) {
                $tNodes = $xpath->query('.//s:t', $si);
                $buf = '';
                if ($tNodes !== false) {
                    foreach ($tNodes as $t) {
                        $buf .= $t->nodeValue ?? '';
                    }
                }
                $strings[] = $buf;
            }
        }
        return $strings;
    }

    /** @return array<int, bool> */
    private static function readDateStyleIndices(ZipArchive $zip): array
    {
        $xml = $zip->getFromName('xl/styles.xml');
        if (!is_string($xml) || $xml === '') {
            return [];
        }
        $dom = new DOMDocument();
        if (!@$dom->loadXML($xml)) {
            return [];
        }
        $xpath = new DOMXPath($dom);
        $xpath->registerNamespace('s', self::MAIN_NS);

        $customDateNumFmts = [];
        $numFmtNodes = $xpath->query('//s:numFmts/s:numFmt');
        if ($numFmtNodes !== false) {
            foreach ($numFmtNodes as $nf) {
                if (!($nf instanceof DOMElement)) {
                    continue;
                }
                $id = (int) $nf->getAttribute('numFmtId');
                $code = strtolower($nf->getAttribute('formatCode'));
                // Loại bỏ màu [Red] / chuỗi trích dẫn "..." rồi kiểm tra ký tự định dạng ngày (y/m/d)
                $cleaned = preg_replace('/\[[^\]]*\]|"[^"]*"/', '', $code) ?? $code;
                if (preg_match('/[yd]/', $cleaned) === 1 && !str_contains($cleaned, '#') && !str_contains($cleaned, '0.0')) {
                    $customDateNumFmts[$id] = true;
                }
            }
        }

        // Built-in Excel date/datetime numFmtIds
        $builtInDateIds = [
            14 => true, 15 => true, 16 => true, 17 => true, 18 => true,
            19 => true, 20 => true, 21 => true, 22 => true,
            27 => true, 28 => true, 29 => true, 30 => true, 31 => true, 32 => true, 33 => true, 34 => true, 35 => true, 36 => true,
            45 => true, 46 => true, 47 => true,
            50 => true, 51 => true, 52 => true, 53 => true, 54 => true, 55 => true, 56 => true, 57 => true, 58 => true,
        ];

        $dateStyleMap = [];
        $xfNodes = $xpath->query('//s:cellXfs/s:xf');
        if ($xfNodes !== false) {
            $idx = 0;
            foreach ($xfNodes as $xf) {
                if ($xf instanceof DOMElement) {
                    $numFmtId = (int) $xf->getAttribute('numFmtId');
                    if (isset($builtInDateIds[$numFmtId]) || isset($customDateNumFmts[$numFmtId])) {
                        $dateStyleMap[$idx] = true;
                    }
                }
                $idx++;
            }
        }
        return $dateStyleMap;
    }

    private static function resolveFirstSheetPath(ZipArchive $zip): string
    {
        $wbXml = $zip->getFromName('xl/workbook.xml');
        $relsXml = $zip->getFromName('xl/_rels/workbook.xml.rels');
        if (is_string($wbXml) && is_string($relsXml)) {
            $wbDom = new DOMDocument();
            $relsDom = new DOMDocument();
            if (@$wbDom->loadXML($wbXml) && @$relsDom->loadXML($relsXml)) {
                $wbXp = new DOMXPath($wbDom);
                $wbXp->registerNamespace('s', self::MAIN_NS);
                $firstSheet = $wbXp->query('//s:sheets/s:sheet[1]')?->item(0);
                if ($firstSheet instanceof DOMElement) {
                    $rId = $firstSheet->getAttributeNS(self::REL_NS, 'id');
                    if ($rId === '') {
                        $rId = $firstSheet->getAttribute('r:id');
                    }
                    if ($rId !== '') {
                        $relsXp = new DOMXPath($relsDom);
                        $relsXp->registerNamespace('r', 'http://schemas.openxmlformats.org/package/2006/relationships');
                        $relNode = $relsXp->query('//r:Relationship[@Id="' . $rId . '"]')?->item(0);
                        if ($relNode instanceof DOMElement) {
                            $target = ltrim($relNode->getAttribute('Target'), '/');
                            if (!str_starts_with($target, 'xl/')) {
                                $target = 'xl/' . $target;
                            }
                            if ($zip->locateName($target) !== false) {
                                return $target;
                            }
                        }
                    }
                }
            }
        }

        return 'xl/worksheets/sheet1.xml';
    }

    /**
     * @param array<int, string> $sharedStrings
     * @param array<int, bool> $dateStyleIndices
     */
    private static function extractCellValue(DOMXPath $xpath, DOMElement $cell, array $sharedStrings, array $dateStyleIndices): string
    {
        $type = $cell->getAttribute('t');
        $styleIdx = $cell->hasAttribute('s') ? (int) $cell->getAttribute('s') : -1;

        if ($type === 'inlineStr') {
            $tNodes = $xpath->query('.//s:is//s:t', $cell);
            $buf = '';
            if ($tNodes !== false) {
                foreach ($tNodes as $t) {
                    $buf .= $t->nodeValue ?? '';
                }
            }
            return $buf;
        }

        $vNode = $xpath->query('./s:v', $cell)?->item(0);
        if (!($vNode instanceof DOMElement)) {
            return '';
        }
        $raw = (string) ($vNode->nodeValue ?? '');

        if ($type === 's') {
            $idx = (int) $raw;
            return $sharedStrings[$idx] ?? '';
        }
        if ($type === 'b') {
            return $raw === '1' ? '1' : '0';
        }
        if ($type === 'str' || $type === 'e') {
            return $raw;
        }

        // Numeric (có thể là ngày Excel serial nếu style là Date)
        if ($raw !== '' && is_numeric($raw)) {
            $num = (float) $raw;
            if ($styleIdx >= 0 && isset($dateStyleIndices[$styleIdx]) && $num > 1 && $num < 2958465) {
                return self::excelSerialToYmd($num);
            }
            // Giữ nguyên số nguyên lớn không dính dấu chấm thập phân thừa
            if (floor($num) == $num && abs($num) < 9e15) {
                return sprintf('%.0f', $num);
            }
        }

        return $raw;
    }

    public static function excelSerialToYmd(float $serial): string
    {
        $days = (int) floor($serial);
        if ($days >= 60) {
            // Excel 1900 leap-year bug (29/02/1900 không tồn tại)
            $days -= 1;
        }
        $base = new \DateTimeImmutable('1899-12-31');
        return $base->modify("+{$days} days")->format('Y-m-d');
    }

    private static function columnLettersToIndex(string $letters): int
    {
        $letters = strtoupper($letters);
        $index = 0;
        $len = strlen($letters);
        for ($i = 0; $i < $len; $i++) {
            $index = $index * 26 + (ord($letters[$i]) - 64);
        }
        return max(0, $index - 1);
    }

    private static function indexToColumnLetters(int $index): string
    {
        $letters = '';
        $n = $index + 1;
        while ($n > 0) {
            $rem = ($n - 1) % 26;
            $letters = chr(65 + $rem) . $letters;
            $n = intdiv($n - 1, 26);
        }
        return $letters;
    }

    private static function xmlEsc(string $val): string
    {
        return htmlspecialchars($val, ENT_XML1 | ENT_QUOTES, 'UTF-8');
    }
}
