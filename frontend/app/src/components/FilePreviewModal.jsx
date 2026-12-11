import { useEffect, useState } from "react";
import { HiOutlineDownload, HiX } from "react-icons/hi";
import { viewStudentFileS } from "../services/files.service";

// Aperçu flottant d'un document (PDF ou image), comme sur Drive.
// Le fichier est demandé en blob avec le cookie de session, puis affiché via une adresse temporaire.
const FilePreviewModal = ({ permanentCode, fileName, onClose }) => {
  const [url, setUrl] = useState(null);
  const [type, setType] = useState("");
  const [error, setError] = useState(null);

  useEffect(() => {
    let cancelled = false;
    let objectUrl = null;

    viewStudentFileS(permanentCode, fileName).then((res) => {
      if (cancelled) return;
      if (!res.success) {
        setError(res.message);
        return;
      }
      objectUrl = URL.createObjectURL(res.file);
      setType(res.file.type);
      setUrl(objectUrl);
    });

    // Libère l'adresse temporaire à la fermeture
    return () => {
      cancelled = true;
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [permanentCode, fileName]);

  // Échap ferme l'aperçu
  useEffect(() => {
    const onKey = (e) => {
      if (e.key === "Escape") onClose();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  const isPdf = type === "application/pdf";
  const isImage = type.startsWith("image/");

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 backdrop-blur-sm p-4"
      onClick={onClose}
    >
      <div
        className="bg-white rounded-2xl shadow-2xl w-full max-w-4xl h-[85vh] flex flex-col overflow-hidden"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="flex items-center justify-between gap-3 px-5 py-3 border-b border-slate-200 shrink-0">
          <p className="text-sm font-semibold text-slate-900 truncate">{fileName}</p>
          <div className="flex items-center gap-2 shrink-0">
            {url && (
              <a
                href={url}
                download={fileName}
                className="flex items-center gap-1.5 text-xs font-medium text-blue-700 border border-blue-200 hover:border-blue-400 px-3 py-1.5 rounded-lg transition-colors"
              >
                <HiOutlineDownload className="w-4 h-4" /> Télécharger
              </a>
            )}
            <button
              onClick={onClose}
              aria-label="Fermer"
              className="p-1.5 rounded-lg text-slate-400 hover:bg-slate-100 hover:text-slate-700 transition-colors"
            >
              <HiX className="w-5 h-5" />
            </button>
          </div>
        </div>

        <div className="flex-1 bg-slate-100 flex items-center justify-center overflow-auto">
          {error && <p className="text-sm text-red-600">{error}</p>}
          {!error && !url && <p className="text-sm text-slate-400">Chargement…</p>}
          {url && isPdf && <iframe src={url} title={fileName} className="w-full h-full border-0" />}
          {url && isImage && <img src={url} alt={fileName} className="max-w-full max-h-full object-contain" />}
          {url && !isPdf && !isImage && (
            <p className="text-sm text-slate-500">
              Aperçu indisponible pour ce type de fichier. Utilisez « Télécharger ».
            </p>
          )}
        </div>
      </div>
    </div>
  );
};

export default FilePreviewModal;
