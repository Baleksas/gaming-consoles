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

// Nulls let the API report missing required numeric values instead of accepting defaults.
export interface ManufacturerRequest {
  name: string
  country: string
  headquartersCity: string
  foundedYear: number | null
  latitude: number | null
  longitude: number | null
}
