# ZPL compatibility fixtures

These fixtures are small, hand-authored representative command streams used to lock down tokenizer and structural-analysis behaviour. They are not claimed to be captured from physical Zebra printers or certified against a particular firmware revision.

- `warehouse-shipping-label.zpl` covers UTF-8 mode, print width/length, label home, text, Code 128, barcode interpretation and a single-copy quantity.
- `printer-command-mix.zpl` covers label sizing/shift, graphic boxes, field comments, text, QR and single-copy quantity.

When printer-originated samples become available, add them separately with the printer family, firmware, capture date and source/provenance recorded. Do not replace these deterministic fixtures with unlabelled captures.
