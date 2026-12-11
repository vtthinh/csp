<?php
declare(strict_types=1);

namespace App\Services;

use RuntimeException;
use ZipArchive;

/**
 * Trình xuất file Excel .xlsx chuẩn OOXML thuần PHP 8.1 bằng ZipArchive (không phụ thuộc Composer CLI).
 * Hỗ trợ nhiều sheet, UTF-8 tiếng Việt hoàn hảo, dòng tiêu đề in đậm nền xám nhạt, tự tính độ rộng cột.
 */
final class ExcelExportService
{
    /**
     * @param array<int, array{name: string, headers: array<int, string>, rows: array<int, array<int, mixed>>}> $sheets
     */
    public static function buildXlsx(array $sheets): string
    {
        if (empty($sheets)) {
            $sheets = [['name' => 'Data', 'headers' => [], 'rows' => []]];
        }

        $tmpFile = tempnam(sys_get_temp_dir(), 'cnhq_xlsx_');
        if ($tmpFile === false) {
            throw new RuntimeException('Không thể tạo file tạm để xuất Excel.');
        }

        $zip = new ZipArchive();
        if ($zip->open($tmpFile, ZipArchive::CREATE | ZipArchive::OVERWRITE) !== true) {
            @unlink($tmpFile);
            throw new RuntimeException('Không thể khởi tạo file Excel .xlsx.');
        }

        $sheetOverrides = '';
        $workbookSheets = '';
        $workbookRels = '';

        foreach ($sheets as $idx => $sheet) {
            $num = $idx + 1;
            $sheetName = self::sanitizeSheetName($sheet['name'] ?: ('Sheet' . $num));
            $sheetXml = self::buildSheetXml($sheet['headers'], $sheet['rows']);
            $zip->addFromString("xl/worksheets/sheet{$num}.xml", $sheetXml);

            $sheetOverrides .= '<Override PartName="/xl/worksheets/sheet' . $num . '.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>';
            $workbookSheets .= '<sheet name="' . htmlspecialchars($sheetName, ENT_XML1 | ENT_QUOTES, 'UTF-8') . '" sheetId="' . $num . '" r:id="rId' . $num . '"/>';
            $workbookRels .= '<Relationship Id="rId' . $num . '" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet' . $num . '.xml"/>';
        }

        $styleRelId = count($sheets) + 1;
        $workbookRels .= '<Relationship Id="rId' . $styleRelId . '" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>';

        $contentTypes = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
            . '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>'
            . '<Default Extension="xml" ContentType="application/xml"/>'
            . '<Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>'
            . '<Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>'
            . $sheetOverrides
            . '</Types>';

        $rootRels = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
            . '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>'
            . '</Relationships>';

        $workbookXml = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">'
            . '<sheets>' . $workbookSheets . '</sheets>'
            . '</workbook>';

        $workbookRelsXml = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
            . $workbookRels
            . '</Relationships>';

        // Style 0: thường (11pt Arial/Calibri), Style 1: Header in đậm nền xanh xám nhạt
        $stylesXml = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">'
            . '<fonts count="2">'
            . '<font><sz val="11"/><name val="Calibri"/></font>'
            . '<font><b/><sz val="11"/><name val="Calibri"/></font>'
            . '</fonts>'
            . '<fills count="3">'
            . '<fill><patternFill patternType="none"/></fill>'
            . '<fill><patternFill patternType="gray125"/></fill>'
            . '<fill><patternFill patternType="solid"><fgColor rgb="FFE2E8F0"/><bgColor indexed="64"/></patternFill></fill>'
            . '</fills>'
            . '<borders count="2">'
            . '<border><left/><right/><top/><bottom/><diagonal/></border>'
            . '<border><left style="thin"><color rgb="FFCBD5E1"/></left><right style="thin"><color rgb="FFCBD5E1"/></right><top style="thin"><color rgb="FFCBD5E1"/></top><bottom style="thin"><color rgb="FFCBD5E1"/></bottom><diagonal/></border>'
            . '</borders>'
            . '<cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>'
            . '<cellXfs count="2">'
            . '<xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1"/>'
            . '<xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1"/>'
            . '</cellXfs>'
            . '</styleSheet>';

        $zip->addFromString('[Content_Types].xml', $contentTypes);
        $zip->addFromString('_rels/.rels', $rootRels);
        $zip->addFromString('xl/workbook.xml', $workbookXml);
        $zip->addFromString('xl/_rels/workbook.xml.rels', $workbookRelsXml);
        $zip->addFromString('xl/styles.xml', $stylesXml);
        $zip->close();

        $binary = (string) file_get_contents($tmpFile);
        @unlink($tmpFile);
        return $binary;
    }

    /**
     * @param array<int, string> $headers
     * @param array<int, array<int, mixed>> $rows
     */
    private static function buildSheetXml(array $headers, array $rows): string
    {
        $colWidths = [];
        foreach ($headers as $cIdx => $h) {
            $colWidths[$cIdx] = min(45, max(12, mb_strlen($h, 'UTF-8') + 4));
        }

        $rowsXml = '';
        $rowNum = 1;

        if (!empty($headers)) {
            $rowsXml .= '<row r="1">';
            foreach ($headers as $cIdx => $h) {
                $ref = self::colLetter($cIdx) . '1';
                $rowsXml .= self::inlineStrCell($ref, $h, 1);
            }
            $rowsXml .= '</row>';
            $rowNum = 2;
        }

        foreach ($rows as $row) {
            $rowsXml .= '<row r="' . $rowNum . '">';
            foreach (array_values($row) as $cIdx => $val) {
                $ref = self::colLetter($cIdx) . $rowNum;
                $strVal = $val === null ? '' : (string) $val;
                $len = mb_strlen($strVal, 'UTF-8');
                if ($len + 3 > ($colWidths[$cIdx] ?? 12)) {
                    $colWidths[$cIdx] = min(50, $len + 3);
                }

                if (is_int($val) || is_float($val)) {
                    $rowsXml .= '<c r="' . $ref . '" s="0"><v>' . $val . '</v></c>';
                } else {
                    $rowsXml .= self::inlineStrCell($ref, $strVal, 0);
                }
            }
            $rowsXml .= '</row>';
            $rowNum++;
        }

        $colsXml = '';
        if (!empty($colWidths)) {
            $colsXml = '<cols>';
            foreach ($colWidths as $cIdx => $width) {
                $n = $cIdx + 1;
                $colsXml .= '<col min="' . $n . '" max="' . $n . '" width="' . $width . '" customWidth="1"/>';
            }
            $colsXml .= '</cols>';
        }

        return '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            . '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">'
            . '<sheetViews><sheetView workbookViewId="0"><pane ySplit="1" topLeftCell="A2" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews>'
            . $colsXml
            . '<sheetData>' . $rowsXml . '</sheetData>'
            . '</worksheet>';
    }

    private static function inlineStrCell(string $ref, string $text, int $styleIndex): string
    {
        // Loại bỏ ký tự điều khiển không hợp lệ trong XML 1.0
        $clean = (string) preg_replace('/[\x00-\x08\x0B\x0C\x0E-\x1F]/', '', $text);
        $escaped = htmlspecialchars($clean, ENT_XML1 | ENT_QUOTES, 'UTF-8');
        return '<c r="' . $ref . '" t="inlineStr" s="' . $styleIndex . '"><is><t xml:space="preserve">' . $escaped . '</t></is></c>';
    }

    private static function colLetter(int $index): string
    {
        $letter = '';
        $n = $index + 1;
        while ($n > 0) {
            $mod = ($n - 1) % 26;
            $letter = chr(65 + $mod) . $letter;
            $n = intdiv($n - 1, 26);
        }
        return $letter;
    }

    private static function sanitizeSheetName(string $name): string
    {
        $clean = preg_replace('/[\\\\\/\?\*\[\]\:]/', ' ', $name) ?? 'Data';
        return mb_substr(trim($clean) ?: 'Data', 0, 31, 'UTF-8');
    }
}
