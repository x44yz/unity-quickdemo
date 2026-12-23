using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace QuickDemo.Engine
{
    public static partial class Utils
    {
        public static Vector3 Truncate(this Vector3 v, float maxLength)
        {
            float maxLengthSquard = maxLength * maxLength;
            if (v.sqrMagnitude <= maxLengthSquard)
                return v;
            v = v.normalized * maxLength;
            return v;
        }

        public static Vector3 SetX(this Vector3 v, float x)
        {
            v.x = x;
            return v;
        }

        public static Vector3 SetY(this Vector3 v, float y)
        {
            v.y = y;
            return v;
        }

        public static Vector3 SetZ(this Vector3 v, float z)
        {
            v.z = z;
            return v;
        }

        public static float ZeroYLength(this Vector3 v)
        {
            v.y = 0f;
            return v.magnitude;
        }

        // sqr - squared
        public static float ZeroYSqrLength(this Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude;
        }

        public static Vector3 Vector3ZeroY(Vector3 v3)
        {
            return Vector3Y(v3, 0);
        }

        public static Vector3 Vector3MaxY(Vector3 v, float y)
        {
            return Vector3Y(v, Mathf.Max(v.y, y));
        }

        public static Vector3 Vector3MinY(Vector3 v, float y)
        {
            return Vector3Y(v, Mathf.Min(v.y, y));
        }

        public static Vector3 Vector3X(Vector3 v, float x)
        {
            v.x = x;
            return v;
        }

        public static Vector3 Vector3Y(Vector3 v, float y)
        {
            v.y = y;
            return v;
        }

        public static Vector3 Vector3Z(Vector3 v, float z)
        {
            v.z = z;
            return v;
        }

        public static T GetOrAddComponent<T>(this GameObject go) where T : Component
        {
            T ret = go.GetComponent<T>();
            if (ret == null)
            {
                ret = go.AddComponent<T>();
            }
            return ret;
        }

        public static bool IsZero(this Vector3 v3)
        {
            return Mathf.Approximately(v3.sqrMagnitude, 0f);
        }

        public static bool IsZero(this float v)
        {
            return Mathf.Approximately(v, 0f);
        }

        public static bool IsEqual(this float v1, float v2)
        {
            return IsZero(v1 - v2);
        }

        public static List<T> ObjToList<T>(object obj)
        {
            switch (obj)
            {
                case List<T> list:
                    return list;
                case IEnumerable<T> genericEnumerable:
                    return genericEnumerable.ToList();
                case IEnumerable enumerable:
                    return enumerable.OfType<T>().ToList();
                default:
                    return new List<T>(0);
            }
        }

        public static float ClampAngle(float lfAngle, float lfMin, float lfMax)
        {
            if (lfAngle < -360f) lfAngle += 360f;
            if (lfAngle > 360f) lfAngle -= 360f;
            return Mathf.Clamp(lfAngle, lfMin, lfMax);
        }
    }
}