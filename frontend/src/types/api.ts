// Mirrors the API's DTOs (backend/src/RetroConsoles.Api/Contracts).

export interface ManufacturerDto {
  id: number
  name: string
  country: string
  headquartersCity: string
  foundedYear: number
  latitude: number
  longitude: number
}

// Body for POST (create) and PUT (full replace). Nulls are rejected by the API as required.
export interface ManufacturerRequest {
  name: string
  country: string
  headquartersCity: string
  foundedYear: number | null
  latitude: number | null
  longitude: number | null
}
