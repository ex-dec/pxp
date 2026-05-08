# Error Codes Reference

The library uses standardized error codes in the format `VAL-TYPE-NUMBER`. These codes help in identifying specific validation failures programmatically or mapping them to localization keys.

## Generic

- `VAL-GEN-001`: Required field missing
- `VAL-GEN-002`: Minimum length not met
- `VAL-GEN-003`: Maximum length exceeded
- `VAL-GEN-004`: Exact length not met
- `VAL-GEN-005`: Uniqueness violation
- `VAL-GEN-006`: Regex pattern mismatch
- `VAL-GEN-007`: Conditional check failed

## String (`VAL-STR`)

- `VAL-STR-001`: No Whitespace allowed
- `VAL-STR-002`: Numeric characters only
- `VAL-STR-003`: Must start with...
- `VAL-STR-004`: Must end with...
- `VAL-STR-005`: Must contain...
- `VAL-STR-006`: Must NOT contain...
- `VAL-STR-007`: Alpha characters only
- `VAL-STR-008`: No special characters
- `VAL-STR-009`: Alpha, spaces, and quotes only
- `VAL-STR-010`: Alphanumeric only
- ... (Case validators 011-017)

## Number (`VAL-NUM`)

- `VAL-NUM-001`: Minimum value
- `VAL-NUM-002`: Maximum value
- `VAL-NUM-003`: Value range
- `VAL-NUM-004`: Decimal places
- `VAL-NUM-005`: Positive number
- `VAL-NUM-006`: Negative number
- `VAL-NUM-007`: Whole number (Integer)
- `VAL-NUM-008`: Non-zero
- `VAL-NUM-009`: Even number
- `VAL-NUM-010`: Odd number
- `VAL-NUM-011`: Divisible by

## Date (`VAL-DAT`)

- `VAL-DAT-001`: Date range/validity error

## File (`VAL-FIL`)

- `VAL-FIL-001`: Invalid file type
- `VAL-FIL-002`: File too large
- `VAL-FIL-003`: File too small
- `VAL-FIL-004`: MIME type failure
- `VAL-FIL-005`: Filename pattern mismatch
- `VAL-FIL-006`: Filename length

## Image (`VAL-IMA`)

- `VAL-IMA-001`: Invalid image type
- `VAL-IMA-002`: Image too large
- `VAL-IMA-003`: Image too small
- `VAL-IMA-004` to `VAL-IMA-006`: Resolution limits
- `VAL-IMA-007`: Aspect ratio
- `VAL-IMA-010`: Square image required
- `VAL-IMA-011`: Portrait image required

## Other

- `VAL-EMAIL-000`: Invalid email
- `VAL-UID-001`: Invalid UUID
- `VAL-IPA-XXX`: IP Address errors
- `VAL-PHN-XXX`: Phone number errors
- `VAL-LOC-XXX`: Location/Coordinate errors
- `VAL-MON-XXX`: Money format/amount errors
- `VAL-URL-XXX`: URL format errors
