# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added <!-- for new features. -->

### Changed <!--  for changes in existing functionality. -->

### Deprecated <!--  for soon-to-be removed features. -->

### Removed <!-- for now removed features. -->

### Fixed <!-- for any bug fixes. -->

### Security <!-- in case of vulnerabilities. -->

## 0.2.0

### Changed

- chore: updated pdftoimage to v6

## 0.1.2

### Changed

- style: Applied CSharpier 1.4.0 formatting (no functional changes)

## 0.1.1

### Fixed

- Standardized NuGet metadata with Arbeidstilsynet as author, an MIT license expression, an embedded icon and Git repository details.

## 0.1.0

### Added

- feat: `PdfSnapshot.VerifyPdf` writes a text snapshot (PdfPig) and one PNG per page (PDFtoImage/PDFium). Pages are compared with SSIM using a mean threshold and a per-window threshold.
