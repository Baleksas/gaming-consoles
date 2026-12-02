// Send null for cleared number fields so the API reports them as required.
export function toNumberOrNull(value: number | string | null): number | null {
  return value === '' || value === null ? null : Number(value)
}
