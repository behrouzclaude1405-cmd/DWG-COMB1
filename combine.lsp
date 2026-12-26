;;; ---------------------------------------------------------------------------
;;; COMB - Combine all DWG files of a folder side by side in one drawing
;;; Revised version : folder-based, any file names (01, 02, A-1, Plan3 ...)
;;;
;;; How to use:
;;;   1) type COMB
;;;   2) select any DWG file inside the folder of drawings
;;;   3) done - nothing else is asked.
;;; Portable EXE (COMB.exe, runs in accoreconsole, no AutoCAD window):
;;;   (setq comb:job-folder "C:/folder") (comb:run-job)
;;;
;;; What it does:
;;;   - all DWG files of the folder are inserted (and exploded) side by side,
;;;     the first page starts at 0,0 ; the gap between two pages is
;;;     comb:gap (default 50 drawing units = 50 mm)
;;;   - every page is aligned: its lower-left corner is placed on the line y=0
;;;   - the page number (001, 002 ...) is written above every page (layer AJNAS,
;;;     colour green, text style Arial, centred - like the sample DXF)
;;;   - saved in the same folder:  <folder>_combined.dwg  and  <folder>_combined.dxf
;;;
;;; Order of pages: natural name order (1, 2, 10  /  01, 02, 10  /  A2, A10).
;;; Files whose name ends with _combined are ignored (outputs of a previous run).
;;; ---------------------------------------------------------------------------

(vl-load-com)

;; ---- settings you may change ----------------------------------------------
(setq comb:gap  50.0)    ; gap between two pages (drawing units, mm)
(setq comb:defw 500.0)   ; page width used only if the size of a page can not be read
(setq comb:numlayer "AJNAS")  ; layer of the page numbers
(setq comb:numcolor 3)        ; colour of the page numbers (3 = green)
(setq comb:numstyle "Arial")  ; text style of the page numbers
(setq comb:numratio 0.216)    ; text height = this x height of the smallest page
(setq comb:numh nil)          ; or a fixed text height, e.g. 806.4 (nil = automatic)
;; ---------------------------------------------------------------------------

;; pad a run of digits with zeros to 8 characters (natural sort)
(defun comb:pad (r)
  (while (< (strlen r) 8)
    (setq r (strcat "0" r))
  )
  r
)

;; natural-sort key of a file name
(defun comb:key (s / i c run out)
  (setq s (strcase s) out "" run "" i 1)
  (while (<= i (strlen s))
    (setq c (substr s i 1))
    (cond
      ((wcmatch c "#")
       (setq run (strcat run c))
      )
      (T
       (if (/= run "")
         (setq out (strcat out (comb:pad run))
               run ""
         )
       )
       (setq out (strcat out c))
      )
    )
    (setq i (1+ i))
  )
  (if (/= run "")
    (setq out (strcat out (comb:pad run)))
  )
  (strcat out "|" s)
)

;; "/" -> "\"
(defun comb:bs (p)
  (vl-string-translate "/" "\\" p)
)

;; delete a file if it exists
(defun comb:del (p)
  (if (findfile p) (vl-file-delete p))
)

;; restore system variables
(defun comb:restore ()
  (if comb:oe (setvar "cmdecho" comb:oe))
  (if comb:oo (setvar "osmode" comb:oo))
  (if comb:oa (setvar "attreq" comb:oa))
  (if comb:of (setvar "filedia" comb:of))
  (if comb:ob (setvar "backgroundplot" comb:ob))
  (setq comb:oe nil comb:oo nil comb:oa nil comb:of nil comb:ob nil)
)

;; error handler
(defun comb:err (msg / k)
  (setq k 0)
  (while (and (> (getvar "cmdactive") 0) (< k 5))
    (command)
    (setq k (1+ k))
  )
  (comb:restore)
  (if (not (member msg '("Function cancelled" "quit / exit abort")))
    (princ (strcat "\nError: " msg))
  )
  (setq *error* comb:olderr)
  (princ)
)

;; ---- page numbers (made like the sample DXF) -------------------------------
;; format : 001, 002 ... (0001 after 999)
(defun comb:fmt (n)
  (cond
    ((< n 10)  (strcat "00" (itoa n)))
    ((< n 100) (strcat "0" (itoa n)))
    (T (itoa n))
  )
)

;; create layer / text style if the drawing does not have them yet
(defun comb:prepare ()
  (if (not (tblsearch "layer" comb:numlayer))
    (entmake (list '(0 . "LAYER") '(100 . "AcDbSymbolTableRecord")
                   '(100 . "AcDbLayerTableRecord")
                   (cons 2 comb:numlayer) '(70 . 0) '(62 . 7)
                   '(6 . "Continuous")))
  )
  (if (not (tblsearch "style" comb:numstyle))
    (entmake (list '(0 . "STYLE") '(100 . "AcDbSymbolTableRecord")
                   '(100 . "AcDbTextStyleTableRecord")
                   (cons 2 comb:numstyle) '(70 . 0) '(40 . 0.0) '(41 . 1.0)
                   '(50 . 0.0) '(71 . 0) '(42 . 2.5) '(3 . "arial.ttf")
                   '(4 . "")))
  )
)

;; write the page number above every page.
;; pages = list of (left bottom right top) in page order
;; text : centred on the page, baseline one text height above the page top,
;;        layer comb:numlayer, colour comb:numcolor, style comb:numstyle
(defun comb:numbers (pages / hmin h i p pt)
  (if pages
    (progn
      (comb:prepare)
      (setq hmin (apply 'min (mapcar '(lambda (r) (- (nth 3 r) (cadr r))) pages)))
      (setq h (if comb:numh comb:numh (* comb:numratio hmin)))
      (setq i 1)
      (foreach p pages
        (setq pt (list (/ (+ (car p) (caddr p)) 2.0) (+ (nth 3 p) h) 0.0))
        (entmake (list '(0 . "TEXT")
                       (cons 8 comb:numlayer)
                       (cons 62 comb:numcolor)
                       (cons 10 pt)
                       (cons 40 h)
                       (cons 1 (comb:fmt i))
                       '(50 . 0.0)
                       '(41 . 1.0)
                       (cons 7 comb:numstyle)
                       '(72 . 1)
                       (cons 11 pt)
                       '(73 . 0)))
        (setq i (1+ i))
      )
      (prompt (strcat "\nPage numbers written: " (itoa (length pages))
                      "  (text height " (rtos h 2 1) ")"))
    )
  )
)

;; -------------------------------------------------------------- main -------

;; combine every DWG of a folder (no dialog). Returns T when at least one page was inserted.
(defun comb:run-folder (folder / files pairs n p i nm full stem cur cx last1 ent
                        done obj mn mx bb minx miny maxx maxy tag dwgout dxfout pgs)
  (setq folder (vl-string-right-trim "/\\" (vl-string-translate "\\" "/" folder)))
  (setq files (vl-directory-files folder "*.dwg" 1))

  ;; skip the current drawing and outputs of previous runs
  (setq cur (if (= (getvar "dwgtitled") 1)
              (strcase (vl-string-translate "\\" "/"
                         (strcat (getvar "dwgprefix") (getvar "dwgname"))))
              ""))
  (setq pairs nil)
  (foreach nm files
    (setq full (strcat folder "/" nm))
    (if (and (/= (strcase full) cur)
             (not (wcmatch (strcase (vl-filename-base nm)) "*_COMBINED")))
      (setq pairs (cons (cons (comb:key nm) nm) pairs))
    )
  )
  (setq pairs (vl-sort pairs '(lambda (a b) (< (car a) (car b)))))
  (setq n (length pairs))

  (if (= n 0)
    (progn (prompt "\nNo DWG files found in that folder.") nil)
    (progn
      (prompt (strcat "\n" (itoa n) " DWG file(s) found, order of pages:"))
      (setq i 1)
      (foreach p pairs
        (prompt (strcat "\n  " (itoa i) " : " (cdr p)))
        (setq i (1+ i))
      )

      ;; ---- insert page by page, first page at 0,0 ----------------------
      (setq cx 0.0 done 0 pgs nil i 0)
      (foreach p pairs
        (setq nm    (cdr p)
              stem  (vl-filename-base nm)
              full  (strcat folder "/" nm)
              last1 (entlast)
              i     (1+ i)
        )
        ;; existing block with this name -> use it,
        ;; otherwise insert the DWG file by its full path
        (if (tblsearch "block" stem)
          (command "_.-insert" stem (list cx 0.0 0.0) 1 1 0)
          (command "_.-insert" full (list cx 0.0 0.0) 1 1 0)
        )
        (setq ent (entlast))
        (if (not (equal last1 ent))
          (progn
            (setq done (1+ done))
            ;; real size of the page
            (setq bb (vl-catch-all-apply
                       '(lambda ()
                          (setq obj (vlax-ename->vla-object ent))
                          (vla-GetBoundingBox obj 'mn 'mx)
                          (list
                            (vlax-safearray->list (vlax-variant-value mn))
                            (vlax-safearray->list (vlax-variant-value mx))
                          )
                        ) nil))
            (if (vl-catch-all-error-p bb)
              (progn
                (prompt (strcat "\n  ** size of " nm " unknown, default width used"))
                (setq pgs (cons (list cx 0.0 (+ cx comb:defw) (* 0.7071 comb:defw)) pgs))
                (setq cx (+ cx comb:defw comb:gap))
              )
              (progn
                (setq minx (car (car bb))  miny (cadr (car bb))
                      maxx (car (cadr bb)) maxy (cadr (cadr bb)))
                ;; left edge of the page on cx, bottom edge on y=0
                (if (or (> (abs (- cx minx)) 1e-6) (> (abs miny) 1e-6))
                  (command "_.move" ent "" (list 0.0 0.0 0.0)
                           (list (- cx minx) (- miny) 0.0))
                )
                (setq pgs (cons (list cx 0.0 (+ cx (- maxx minx)) (- maxy miny)) pgs))
                (setq cx (+ cx (- maxx minx) comb:gap))
              )
            )
            (command "_.explode" ent)
            (prompt (strcat "\n[" (itoa i) "/" (itoa n) "] " nm))
          )
          (prompt (strcat "\n  ** could not insert: " nm))
        )
      )
      ;; ---- page numbers above the pages --------------------------------
      (comb:numbers (reverse pgs))
      (command "_.zoom" "_e")
      (prompt (strcat "\nInserted " (itoa done) " of " (itoa n) " pages."))

      ;; ---- output files (same folder) ------------------------------------
      (setq tag (vl-filename-base folder))
      (setq tag (if (or (null tag) (= tag "")) "combined" (strcat tag "_combined")))
      (setq dwgout (strcat folder "/" tag ".dwg")
            dxfout (strcat folder "/" tag ".dxf"))

      (comb:del dwgout)
      (command "_.saveas" "" dwgout)

      (comb:del dxfout)
      (command "_.dxfout" dxfout "16")

      (prompt "\n---- Output files ----")
      (foreach o (list dwgout dxfout)
        (prompt (strcat "\n  " (if (findfile o) "[OK]      " "[missing] ") o))
      )
      (> done 0)
    )
  )
)

;; set system variables / restore them
(defun comb:begin ()
  (setq comb:olderr *error*
        *error*     comb:err
        comb:oe     (getvar "cmdecho")
        comb:oo     (getvar "osmode")
        comb:oa     (getvar "attreq")
        comb:of     (getvar "filedia")
        comb:ob     (getvar "backgroundplot")
  )
  (setvar "cmdecho" 0)
  (setvar "osmode" 0)
  (setvar "attreq" 0)
  (setvar "filedia" 0)
  (setvar "backgroundplot" 0)
)

;; called by the portable COMB.exe after it has set comb:job-folder
(defun comb:run-job (/ ok)
  (comb:begin)
  (setq ok (comb:run-folder comb:job-folder))
  (comb:restore)
  (setq *error* comb:olderr)
  (prompt (if ok "\nCOMB job finished OK." "\nCOMB job finished with issues."))
  (princ)
)

;; interactive command
(defun c:comb (/ f)
  (comb:begin)
  ;; select any DWG inside the folder of drawings
  (setq f (getfiled "Select any DWG file inside the folder of drawings"
                    (getvar "dwgprefix") "dwg" 0))
  (if f
    (comb:run-folder (vl-filename-directory f))
    (prompt "\nCancelled.")
  )
  (comb:restore)
  (setq *error* comb:olderr)
  (princ)
)

(princ "\nCOMB loaded. Type COMB to combine all DWG files of a folder.")
(princ)
