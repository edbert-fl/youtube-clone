import styles from "../app/page.module.css";

type DeleteButtonProps = {
  onClick: () => void;
  disabled?: boolean;
  label?: string;
};

export function DeleteButton({
  onClick,
  disabled = false,
  label = "Delete video",
}: DeleteButtonProps) {
  return (
    <button
      type="button"
      className={styles.deleteButton}
      disabled={disabled}
      aria-label={disabled ? "Deleting video" : label}
      onClick={onClick}
    >
      <TrashIcon />
    </button>
  );
}

function TrashIcon() {
  return (
    <svg width="20" height="20" viewBox="0 0 24 24" fill="currentColor" aria-hidden>
      <path d="M6 19c0 1.1.9 2 2 2h8c1.1 0 2-.9 2-2V7H6v12zM19 4h-3.5l-1-1h-5l-1 1H5v2h14V4z" />
    </svg>
  );
}
