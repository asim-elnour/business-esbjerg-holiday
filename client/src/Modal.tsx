import { useEffect, useRef, type FormEvent, type ReactNode } from "react";

interface ModalProps {
  title: string;
  // jumle qasire taht el esm, ashan yifham shu byisir
  text?: string;
  // areed, lal window elli fih jadwal el ayyam
  wide?: boolean;
  error: string;
  // el zirr el aswad: Save, Ask, Send aw Delete
  submit: string;
  // zirr el sakker: Cancel, bas bi window ilghaa el ijaza "Back", ashan kalimet Cancel hunak btlakhbit
  close?: string;
  // ahmar, lal masih
  danger?: boolean;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
  onClose: () => void;
  children: ReactNode;
}

// window foq el safha: el esm foq w el azrar taht byidallu, bas el nuss byitharrak.
// el browser bighatti el baqi bi ramadi w ma byikhalli tikbus aleih, w Esc bisakkro
export function Modal({
  title,
  text,
  wide = false,
  error,
  submit,
  close = "Cancel",
  danger = false,
  onSubmit,
  onClose,
  children,
}: ModalProps) {
  const dialog = useRef<HTMLDialogElement>(null);

  // showModal() btishtaghil bas min JavaScript. StrictMode bishaghil el effect marratein, fa bas iza msakkar
  useEffect(() => {
    if (!dialog.current?.open) dialog.current?.showModal();
    // el cursor bi awwal khana; ghair heik Chrome byhuttu ala el nuss lamma byitharrak
    dialog.current?.querySelector<HTMLElement>("input, select")?.focus();
  }, []);

  return (
    <dialog ref={dialog} aria-label={title} className={wide ? "wide" : undefined} onClose={onClose}>
      <div className="window-head">
        <h2>{title}</h2>
        {text && <p className="hint">{text}</p>}
      </div>

      <form onSubmit={onSubmit}>
        <div className="window-body">{children}</div>

        <div className="window-foot">
          {error && <p className="error">{error}</p>}
          <button type="button" onClick={onClose}>
            {close}
          </button>
          <button type="submit" className={danger ? "danger" : undefined}>
            {submit}
          </button>
        </div>
      </form>

      {/* el X akhir wahad ashan el cursor ma yiji aleih, bas byiban ala satr el esm */}
      <button type="button" className="close" aria-label="Close" onClick={onClose}>
        <svg viewBox="0 0 24 24" aria-hidden="true">
          <path d="M6 6l12 12M18 6L6 18" />
        </svg>
      </button>
    </dialog>
  );
}
